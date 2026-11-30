**한국어** | [English](README.md)

# AddressablesTools

Unity 없이 Addressables 카탈로그를 읽고 수정합니다. 독립 JSON 파일, 바이너리 카탈로그(v1~v3), 카탈로그 TextAsset이 든 UnityFS 번들을 지원합니다.

## 다운로드

[릴리즈](https://github.com/snowyegret23/AddressablesTools/releases)에서 Windows x64 또는 Linux x64용 파일을 받으세요. 자체 포함(self-contained) 빌드는 .NET 설치가 필요 없고, 프레임워크 종속 빌드는 .NET 8 런타임이 필요합니다.

## 사용법

Windows에서는 `Example.exe`, Linux에서는 `./Example`을 실행합니다. JSON, 바이너리, 번들 카탈로그를 입력할 수 있습니다.

```powershell
.\Example.exe searchasset catalog.json
.\Example.exe patchbundle catalog.json example.bundle --output catalog.patched.json --crc 123456789
```

- `searchasset`: 에셋 키로 검색하고 필요한 번들을 표시합니다.
- `patchbundle`: 지정한 번들 항목 하나를 수정해 새 카탈로그에 저장합니다. 정확한 번들 이름이나 내부 ID를 사용하고, `--crc`(Unity AssetBundle CRC), `--hash`(16진수 32자리), `--size`(바이트) 중 하나 이상을 지정하세요.
- `patchcrc`: 모든 번들의 CRC를 0으로 바꿉니다. 입력 파일을 교체하고 원본은 `.old`로 남깁니다.

`--hash`는 개별 번들 항목의 해시를 바꾸는 옵션입니다. 카탈로그의 `.hash` 파일이나 캐시는 갱신하지 않습니다.

지원 형식, 제한 사항, 라이브러리 API는 [카탈로그 호환성 문서(영어)](docs/catalog-compatibility.md)를 참고하세요.
