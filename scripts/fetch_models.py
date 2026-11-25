"""Baixa apenas artefatos versionados e confere SHA-256 antes de instalar no cache."""
from argparse import ArgumentParser
import hashlib
from pathlib import Path
from urllib.request import urlopen

ROOT = Path(__file__).resolve().parents[1] / '.local'
E5 = 'https://huggingface.co/intfloat/multilingual-e5-small/resolve/614241f622f53c4eeff9890bdc4f31cfecc418b3/'
QWEN = 'https://huggingface.co/onnx-community/Qwen2.5-0.5B-Instruct/resolve/22942cb7d7ba4cc81bb4673549ca4d4614469b5e/'
FILES = {
    'e5/tokenizer.json': (E5+'tokenizer.json', '0b44a9d7b51c3c62626640cda0e2c2f70fdacdc25bbbd68038369d14ebdf4c39'),
    'e5/model_quantized.onnx': (E5+'onnx/model_qint8_avx512_vnni.onnx', 'dd476dd0c2514e9b9be83aeb3853fac0763e0bdf4a71645407587d77c48a2d88'),
    'onnx-qwen/tokenizer.json': (QWEN+'tokenizer.json', 'a8506e7111b80c6d8635951a02eab0f4e1a8e4e5772da83846579e97b16f61bf'),
    'onnx-qwen/model_q4.onnx': (QWEN+'onnx/model_q4.onnx', '09235a3b1c135cd04ef570e5053b5c079e028078a2cc5f76ba6a251e91bf3296'),
}


def checksum(path):
    with path.open('rb') as file:
        return hashlib.file_digest(file, 'sha256').hexdigest()


def main():
    p = ArgumentParser(description=__doc__)
    p.add_argument('--embeddings-only', action='store_true')
    args = p.parse_args()
    for name, (url, expected) in FILES.items():
        if args.embeddings_only and not name.startswith('e5/'):
            continue
        path = ROOT / name
        path.parent.mkdir(parents=True, exist_ok=True)
        if path.exists() and checksum(path) == expected:
            print(f'OK cache: {name}', flush=True)
            continue
        print(f'Baixando: {name}', flush=True)
        tmp = path.with_suffix(path.suffix + '.part')
        try:
            with urlopen(url, timeout=60) as src, tmp.open('wb') as dest:
                for chunk in iter(lambda: src.read(1024 * 1024), b''):
                    dest.write(chunk)
            if checksum(tmp) != expected:
                raise SystemExit(f'SHA-256 divergente: {name}')
            tmp.replace(path)
        finally:
            tmp.unlink(missing_ok=True)


if __name__ == '__main__':
    main()
