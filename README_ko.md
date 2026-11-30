[English](README.md) | **한국어**

# AddressablesTools

Unity 없이 Addressables 카탈로그를 읽고 수정합니다. 독립 JSON 파일, 바이너리 카탈로그(v1~v3), 카탈로그 TextAsset이 든 UnityFS 번들을 지원합니다.

## 다운로드

[릴리즈](https://github.com/snowyegret23/AddressablesTools/releases)에서 Windows x64 또는 Linux x64용 파일을 받으세요. 자체 포함(self-contained) 빌드는 .NET 설치가 필요 없고, 프레임워크 종속 빌드는 .NET 8 런타임이 필요합니다.

## 사용법

아래 예시는 PowerShell 기준입니다. Linux에서는 `.\Example.exe` 대신 `./Example`을 실행하세요.

### 에셋을 불러오는 데 필요한 번들 찾기

```powershell
.\Example.exe searchasset catalog.json
```

입력창이 뜨면 에셋 키의 일부를 입력하세요. 일치하는 항목과 필요한 번들이 표시됩니다.

### 수정한 번들 하나의 정보를 카탈로그에 반영하기

```powershell
.\Example.exe patchbundle catalog.json my-fonts.bundle --output catalog.patched.json --crc 123456789
```

`catalog.json`에서 `my-fonts.bundle` 항목을 찾아 CRC를 바꾸고, 결과를 `catalog.patched.json`에 저장합니다. 원본 카탈로그는 그대로 두고, `my-fonts.bundle` 파일은 열지 않습니다.

예시 숫자 대신 수정한 번들의 Unity AssetBundle CRC를 넣으세요. 해당 항목의 CRC 검사만 끄려면 `--crc 0`을 쓰면 됩니다. `--hash`(16진수 32자리)나 `--size`(바이트)도 지정할 수 있습니다.

### 모든 번들의 CRC 검사 끄기

```text
.\Example.exe patchcrc <catalog.json|catalog.bin|catalog.bundle>
```

`< >`와 `|`는 빼고 카탈로그 경로 하나만 입력하세요. `.bundle`은 카탈로그가 들어 있는 UnityFS 번들이어야 합니다. 입력 파일을 교체하고 원본은 파일명 뒤에 `.old`를 붙여 저장합니다. 같은 이름의 백업이 있으면 덮어씁니다.

### 바이너리·번들 카탈로그

첫 번째 인자에 실제 카탈로그 파일을 넣고, 출력은 입력과 같은 형식으로 지정하세요.

```powershell
.\Example.exe patchbundle catalog.bin my-fonts.bundle --output catalog.patched.bin --crc 0
.\Example.exe patchbundle catalog.bundle my-fonts.bundle --output catalog.patched.bundle --crc 0
```

`catalog.bundle`은 카탈로그가 들어 있는 파일이고, `my-fonts.bundle`은 수정할 항목의 이름입니다. 이 도구는 카탈로그의 `.hash` 파일이나 캐시는 갱신하지 않습니다.

지원 형식, 제한 사항, 라이브러리 API는 [카탈로그 호환성 문서(영어)](docs/catalog-compatibility.md)를 참고하세요.

## 면책 및 상표 고지

이 프로젝트는 Unity Technologies 또는 그 계열사의 후원을 받지 않으며, 이들과 제휴 관계가 없습니다. Unity는 미국 및 기타 지역에서 Unity Technologies 또는 그 계열사의 상표 또는 등록상표입니다.

이 소프트웨어는 보증 없이 있는 그대로 제공됩니다. 관계 법령이 허용하는 범위에서 사용자는 소프트웨어를 본인의 책임으로 사용하며, 사용 방법과 그 결과에 대한 책임을 집니다.
