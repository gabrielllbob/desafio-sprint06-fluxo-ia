"""Provedores de geração. Endpoints e parâmetros são configuração do operador."""
from dataclasses import dataclass
import json
import os
from urllib.request import Request, build_opener, ProxyHandler

TEMPERATURE = 0.0
MAX_TOKENS = 200
LOCAL_HTTP = build_opener(ProxyHandler({}))


class ModelError(Exception):
    """Falha de transporte ou resposta inválida do provedor."""


@dataclass(frozen=True)
class Completion:
    text: str
    input: int
    output: int


class LocalModel:
    def __init__(self, port=8086, label='qwen2.5-1.5b'):
        self.url = f'http://127.0.0.1:{int(port)}/v1/chat/completions'
        self.label = label

    def reply(self, system, user):
        params = {'model': self.label, 'messages': [
            {'role': 'system', 'content': system}, {'role': 'user', 'content': user}],
            'temperature': TEMPERATURE, 'max_tokens': MAX_TOKENS, 'seed': 42, 'stream': False}
        try:
            request = Request(self.url, json.dumps(params).encode('utf-8'),
                              {'Content-Type': 'application/json'})
            with LOCAL_HTTP.open(request, timeout=40) as response:
                result = json.load(response)
            text = result['choices'][0]['message']['content'].strip()
            return Completion(text, result['usage']['prompt_tokens'], result['usage']['completion_tokens'])
        except (OSError, KeyError, ValueError, IndexError, TypeError, AttributeError) as exc:
            raise ModelError('Provedor local indisponível.') from exc


class BedrockModel:
    def __init__(self, region, model_id):
        import boto3
        from botocore.config import Config

        self.label = model_id
        self.client = boto3.client('bedrock-runtime', region_name=region,
                                   config=Config(connect_timeout=4, read_timeout=40,
                                                 retries={'total_max_attempts': 1}))
        gid, version = os.getenv('BEDROCK_GUARDRAIL_ID'), os.getenv('BEDROCK_GUARDRAIL_VERSION')
        if bool(gid) != bool(version):
            raise ValueError('Configure o identificador e a versão do guardrail juntos.')
        self.guardrail = {'guardrailIdentifier': gid, 'guardrailVersion': version} if gid else None

    def reply(self, system, user):
        from botocore.exceptions import BotoCoreError, ClientError

        try:
            cfg = {'guardrailConfig': self.guardrail} if self.guardrail else {}
            result = self.client.converse(modelId=self.label, system=[{'text': system}],
                    messages=[{'role': 'user', 'content': [{'text': user}]}],
                    inferenceConfig={'maxTokens': MAX_TOKENS, 'temperature': TEMPERATURE}, **cfg)
            text = ('SEM BASE' if result.get('stopReason') in {'guardrail_intervened', 'content_filtered'} else
                    ' '.join(s['text'] for s in result['output']['message']['content'] if 'text' in s))
            return Completion(text.strip(), result['usage']['inputTokens'], result['usage']['outputTokens'])
        except (BotoCoreError, ClientError, KeyError, TypeError) as exc:
            raise ModelError('Provedor Bedrock indisponível.') from exc


def configured_model():
    provider = os.getenv('FLUXO_PROVIDER', 'local')
    if provider == 'local':
        return LocalModel(os.getenv('FLUXO_LLM_PORT', 8086), os.getenv('FLUXO_MODEL', 'qwen2.5-1.5b'))
    if provider == 'bedrock':
        return BedrockModel(os.environ['AWS_REGION'], os.environ['BEDROCK_MODEL_ID'])
    if provider == 'onnx':
        from ai.native_model import OnnxModel

        return OnnxModel(os.environ['FLUXO_ONNX_DIR'], os.getenv('FLUXO_MODEL', 'qwen2.5-0.5b-onnx'))
    raise ValueError('FLUXO_PROVIDER inválido.')
