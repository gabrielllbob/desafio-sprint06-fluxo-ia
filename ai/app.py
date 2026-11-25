from contextlib import asynccontextmanager
from hmac import compare_digest
import json
import os
from pathlib import Path
import secrets
from urllib.error import HTTPError
from urllib.request import Request

from fastapi import Depends, FastAPI, Header, HTTPException
from pydantic import BaseModel, ConfigDict, StringConstraints
from typing import Annotated

from ai.agent import Agent, DEFAULT_THRESHOLD
from ai.index import load_documents, semantic_index
from ai.models import LOCAL_HTTP, ModelError, configured_model

ROOT = Path(__file__).resolve().parents[1]


def protocol_lookup(token: str):
    port = int(os.getenv('FLUXO_API_PORT', 5086))

    def lookup(code):
        req = Request(f'http://127.0.0.1:{port}/internal/protocols/{code}', headers={'X-Fluxo-Internal': token})
        try:
            with LOCAL_HTTP.open(req, timeout=4) as response:
                return json.load(response)
        except HTTPError as exc:
            if exc.code == 404:
                return None
            raise ModelError('Consulta interna indisponível.') from exc
        except (OSError, ValueError) as exc:
            raise ModelError('Consulta interna indisponível.') from exc
    return lookup


def build_agent(token):
    docs = load_documents(ROOT / 'knowledge')
    index = semantic_index(docs, ROOT / '.local' / 'e5')
    return Agent(index, configured_model(), protocol_lookup(token), float(os.getenv('FLUXO_MIN_SCORE', DEFAULT_THRESHOLD)))


def create_app(factory=build_agent, internal_token=None):
    @asynccontextmanager
    async def lifespan(app):
        token = internal_token if internal_token is not None else os.environ.get('FLUXO_INTERNAL_TOKEN', '')
        if len(token.encode('utf-8')) < 24 or not token.isascii():
            raise RuntimeError('Defina FLUXO_INTERNAL_TOKEN ASCII com pelo menos 24 caracteres.')
        app.state.internal_token = token
        app.state.agent = factory(token)
        yield

    app = FastAPI(title='Fluxo IA • serviço interno', lifespan=lifespan, docs_url=None,
                  redoc_url=None, openapi_url=None)

    def require_internal(x_fluxo_internal: Annotated[str, Header()] = ''):
        if not compare_digest(x_fluxo_internal.encode(), app.state.internal_token.encode()):
            raise HTTPException(401, 'Acesso interno necessário.')

    @app.get('/health')
    def health():
        return {'status': 'ok'}

    @app.get('/catalog', dependencies=[Depends(require_internal)])
    def catalog():
        return app.state.agent.index.catalog()

    @app.post('/ask', dependencies=[Depends(require_internal)])
    def ask(body: Ask):
        return app.state.agent.ask(body.message)

    return app


class Ask(BaseModel):
    model_config = ConfigDict(extra='forbid', hide_input_in_errors=True)
    message: Annotated[str, StringConstraints(strip_whitespace=True, min_length=1, max_length=500)]


app = create_app()
