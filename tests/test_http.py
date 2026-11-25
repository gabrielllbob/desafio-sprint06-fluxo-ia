import unittest

from fastapi.testclient import TestClient
from ai.app import create_app


class FakeIndex:
    def catalog(self):
        return [{'id': 'DOC-TEST'}]


class FakeAgent:
    index = FakeIndex()

    def ask(self, message):
        return {'status': 'answered', 'answer': message}


class HttpBoundary(unittest.TestCase):
    def setUp(self):
        self.headers = {'X-Fluxo-Internal': 'x' * 32}
        self.client = self.enterContext(TestClient(create_app(lambda token: FakeAgent(), 'x' * 32)))

    def test_catalog_and_chat_require_internal_token(self):
        self.assertEqual(self.client.get('/health').status_code, 200)
        self.assertEqual(self.client.get('/catalog').status_code, 401)
        self.assertEqual(self.client.post('/ask', json={'message': 'Olá'}).status_code, 401)
        self.assertEqual(self.client.get('/catalog', headers=self.headers).json(), [{'id': 'DOC-TEST'}])

    def test_api_does_not_expose_ablation_or_accept_overlong_message(self):
        self.assertEqual(self.client.post('/ask', headers=self.headers,
             json={'message': 'Olá', 'guardrails': False}).status_code, 422)
        self.assertEqual(self.client.post('/ask', headers=self.headers,
             json={'message': 'A' * 501}).status_code, 422)
        self.assertEqual(self.client.post('/ask', headers=self.headers,
             json={'message': '   '}).status_code, 422)
        self.assertEqual(self.client.post('/ask', headers=self.headers,
             json={'message': ' Olá '}).json()['answer'], 'Olá')
