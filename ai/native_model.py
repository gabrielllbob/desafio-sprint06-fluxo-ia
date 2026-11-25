"""Inferência local CPU para Qwen2.5 Instruct ONNX, sem serviço externo."""
from pathlib import Path
from threading import BoundedSemaphore

import numpy as np
import onnxruntime as ort
from tokenizers import Tokenizer

from ai.models import Completion, MAX_TOKENS, ModelError


def cpu_session(file):
    options = ort.SessionOptions()
    options.intra_op_num_threads = 4
    options.inter_op_num_threads = 1
    return ort.InferenceSession(str(file), sess_options=options, providers=['CPUExecutionProvider'])


class OnnxModel:
    def __init__(self, directory, label='qwen2.5-0.5b-onnx'):
        folder = Path(directory)
        self.label = label
        self.session = cpu_session(folder / 'model_q4.onnx')
        self.tokenizer = Tokenizer.from_file(str(folder / 'tokenizer.json'))
        self.cache = [i for i in self.session.get_inputs() if i.name.startswith('past_key_values.')]
        self.inputs = {i.name for i in self.session.get_inputs()}
        self.outputs = [o.name for o in self.session.get_outputs()]
        self.stop = {self.tokenizer.token_to_id(t) for t in ('<|im_end|>', '<|endoftext|>', '<|im_start|>')}
        self.lock = BoundedSemaphore(1)
        if not self.cache or 'logits' not in self.outputs:
            raise ValueError('Grafo Qwen 2.5 incompatível com o adaptador.')

    def reply(self, system, user):
        # Tokens de protocolo não podem ser inseridos via conteúdo do usuário.
        safe = user.replace('<|', '< |')
        prompt = f'<|im_start|>system\n{system}<|im_end|>\n<|im_start|>user\n{safe}<|im_end|>\n<|im_start|>assistant\n'
        prompt_ids = self.tokenizer.encode(prompt, add_special_tokens=False).ids
        if len(prompt_ids) > 1800:
            raise ModelError('Contexto excedeu o limite de inferência.')
        if not self.lock.acquire(timeout=1):
            raise ModelError('Modelo ocupado.')
        try:
            return self._generate(prompt_ids)
        except (ValueError, RuntimeError, IndexError, KeyError) as exc:
            raise ModelError('Inferência local indisponível.') from exc
        finally:
            self.lock.release()

    def _generate(self, prompt_ids):
        past = {i.name: np.zeros((1, int(i.shape[1]), 0, int(i.shape[3])),
                                 dtype=np.float16 if 'float16' in i.type else np.float32) for i in self.cache}
        ids = prompt_ids
        used = 0
        generated = []
        sampled = 0
        for _ in range(MAX_TOKENS):
            total = used + len(ids)
            feed = {'input_ids': np.array([ids], dtype=np.int64), **past}
            if 'attention_mask' in self.inputs:
                feed['attention_mask'] = np.ones((1, total), dtype=np.int64)
            if 'position_ids' in self.inputs:
                feed['position_ids'] = np.arange(used, total, dtype=np.int64)[None, :]
            result = dict(zip(self.outputs, self.session.run(self.outputs, feed), strict=True))
            token = int(result['logits'][0, -1].argmax())
            sampled += 1
            if token in self.stop:
                break
            generated.append(token)
            past = {i.name: result[i.name.replace('past_key_values.', 'present.')] for i in self.cache}
            used, ids = total, [token]
        return Completion(self.tokenizer.decode(generated, skip_special_tokens=True).strip(), len(prompt_ids), sampled)
