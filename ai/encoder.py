"""Camada E5 pequena em ONNX Runtime: prefixos distintos e média com máscara."""
from pathlib import Path

import numpy as np
from tokenizers import Tokenizer

from ai.native_model import cpu_session


class E5Encoder:
    def __init__(self, folder):
        folder = Path(folder)
        self.session = cpu_session(folder / 'model_quantized.onnx')
        self.tokenizer = Tokenizer.from_file(str(folder / 'tokenizer.json'))
        self.tokenizer.enable_truncation(max_length=512)
        self.inputs = {item.name for item in self.session.get_inputs()}

    def encode(self, text):
        t = self.tokenizer.encode(text)
        arrays = {'input_ids': t.ids, 'attention_mask': t.attention_mask, 'token_type_ids': t.type_ids}
        feed = {name: np.array([arrays[name]], dtype=np.int64) for name in self.inputs}
        hidden = self.session.run(['last_hidden_state'], feed)[0][0]
        mask = np.array(t.attention_mask, dtype=np.float32)
        return (hidden * mask[:, None]).sum(axis=0) / mask.sum()
