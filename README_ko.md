[English](README.md) | **한국어**

# AddressablesTools

Unity 없이 Addressables 카탈로그를 읽고 수정합니다. 독립 JSON 파일, 바이너리 카탈로그(v1~v3), 카탈로그 TextAsset이 든 UnityFS 번들을 지원합니다.

## 다운로드

[릴리즈](https://github.com/snowyegret23/AddressablesTools/releases)에서 Windows x64 또는 Linux x64용 파일을 받으세요. 자체 포함(self-contained) 빌드는 .NET 설치가 필요 없고, 프레임워크 종속 빌드는 .NET 8 런타임이 필요합니다.

## 사용법

Windows에서는 `Example.exe`, Linux에서는 `./Example`을 실행합니다. JSON, 바이너리, 번들 카탈로그를 입력할 수 있습니다.

```powershell
.\Example.exe searchasset catalog.json
.\Example.exe patchbundle catalog.json example.bundle --output catalog.patched.json --crc 123456789
.\Example.exe patchcrc catalog.json
```

- `searchasset`: 에셋 키로 검색하고 필요한 번들을 표시합니다.
- `patchbundle <카탈로그> <번들 이름 또는 내부 ID>`: 카탈로그에서 번들 항목 하나를 수정해 새 카탈로그를 저장합니다. 두 번째 인자는 수정할 항목을 고르는 데만 쓰이며, 해당 번들 파일은 열거나 수정하지 않습니다. 카탈로그가 `catalog.bundle`에 들어 있다면 첫 번째 인자로 지정하고 출력 확장자도 `.bundle`로 쓰세요. `--crc`(Unity AssetBundle CRC), `--hash`(16진수 32자리), `--size`(바이트) 중 하나 이상을 지정하세요.
- `patchcrc`: 모든 번들의 CRC를 0으로 바꿉니다. 입력 파일을 교체하고 원본을 `catalog.json.old`로 남깁니다. 기존 `.old` 백업은 덮어씁니다.

`--hash`는 개별 번들 항목의 해시를 바꾸는 옵션입니다. 카탈로그의 `.hash` 파일이나 캐시는 갱신하지 않습니다.

지원 형식, 제한 사항, 라이브러리 API는 [카탈로그 호환성 문서(영어)](docs/catalog-compatibility.md)를 참고하세요.

## 면책 및 상표 고지

이 프로젝트는 Unity Technologies 또는 그 계열사의 후원을 받지 않으며, 이들과 제휴 관계가 없습니다. Unity는 미국 및 기타 지역에서 Unity Technologies 또는 그 계열사의 상표 또는 등록상표입니다.

이 소프트웨어는 보증 없이 있는 그대로 제공됩니다. 관계 법령이 허용하는 범위에서 사용자는 소프트웨어를 본인의 책임으로 사용하며, 사용 방법과 그 결과에 대한 책임을 집니다.
