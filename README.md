# VRC Link Converter

YouTube 링크를 복사하면 VRChat에서 쓸 수 있도록 앞에 KSync 주소를 자동으로 붙여 줍니다.

[Windows x64 다운로드](https://github.com/Mintori04/VRCLinkConverter/releases/latest/download/VRCLinkConverter.exe) · [릴리스 목록](https://github.com/Mintori04/VRCLinkConverter/releases)

![YouTube 링크를 변환한 메인 화면](docs/main.png)

변환된 링크는 클립보드에 바로 저장됩니다.

```text
https://youtu.be/-QxO5wZJsJY
↓
https://ksync.arcanescripts.com/custom/redir-url?videoUrl=https://youtu.be/-QxO5wZJsJY
```

## 사용법

1. Windows 11 x64에서 `VRCLinkConverter.exe`를 실행합니다. .NET은 따로 설치할 필요가 없습니다.
2. **클립보드 감시 중**이 표시되면 YouTube 영상 링크를 복사합니다.
3. VRChat 월드의 비디오 플레이어에 그대로 붙여넣습니다.

일반 영상, Shorts, 라이브, 모바일 링크와 `youtu.be` 단축 링크를 지원합니다. 링크만 따로 복사해야 합니다. 설명이 섞인 글이나 재생목록만 있는 주소, 이미지, 파일은 건드리지 않습니다.

### 원본 링크가 필요할 때

**원본 복사**를 누르면 자동 변환이 켜져 있어도 원래 주소를 복사할 수 있습니다.

필요할 때만 변환하려면 감시 스위치를 끄고, 원본 URL을 붙여넣은 뒤 **링크 변환 및 복사**를 누르세요.

### 프로그램 종료

기본 설정에서는 창을 닫아도 자동 변환이 계속됩니다. 완전히 종료하려면 작업 표시줄의 트레이 아이콘을 우클릭하고 **종료**를 선택하세요. 아이콘을 더블클릭하면 창이 다시 열립니다.

## 영상이 재생되지 않을 때

먼저 시작 시간이나 재생목록 정보가 빠진 짧은 주소(`https://youtu.be/영상ID`)로 시도해 보세요. 기본 KSync 서버를 쓴다면 설정에서 **원본 링크 바로 연결**을 선택하세요. URL 전체를 인코딩하면 서버에서 거부할 수 있습니다.

링크가 변환돼도 월드의 비디오 플레이어, KSync 서버 상태, 영상의 재생 제한에 따라 재생이 안 될 수 있습니다.

## 설정과 개인정보

설정에서 Windows 시작 시 실행, 변환 알림, 창을 닫을 때의 동작과 리다이렉트 서버를 바꿀 수 있습니다. 설정 파일은 `%LOCALAPPDATA%\VRCLinkConverter\settings.json`에 저장됩니다.

링크 변환은 PC에서 처리합니다. 프로그램은 복사한 내용을 서버로 보내거나 복사 기록을 저장하지 않습니다. 변환된 링크를 플레이어에서 열면 원본 주소와 그 안에 포함된 정보가 리다이렉트 서버로 전달됩니다.

다른 앱이 클립보드 기록이나 기기 간 동기화 여부를 지정한 항목은 자동 변환하지 않습니다. 직접 변환해 복사하면 새 일반 텍스트로 저장됩니다.

VRC Link Converter는 개인이 만든 비공식 도구입니다. VRChat, YouTube, KSync에서 제공하거나 운영하는 프로그램이 아닙니다.

## 빌드

.NET 10 기반의 WPF 프로젝트입니다. [WPF UI](https://github.com/lepoco/wpfui)와 [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet)을 사용합니다.

Windows에서 .NET 10 SDK를 설치한 뒤 저장소 루트에서 실행합니다.

```powershell
dotnet build VRCLinkConverter.slnx -c Release
dotnet run --project VRCLinkConverter
```

런타임을 포함한 단일 실행 파일은 다음 명령으로 만듭니다.

```powershell
dotnet publish VRCLinkConverter -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None
```

빌드 결과는 `VRCLinkConverter\bin\Release\net10.0-windows\win-x64\publish\`에 생성됩니다.

### 테스트

```powershell
# URL 변환 및 설정 저장
dotnet run --project Tests -c Release

# 별도 Windows 환경에서 UI 및 클립보드 동작 확인
dotnet run --project Tests -c Release -- --isolated

# 앱 시작 및 종료 확인 (실행 중인 VRC Link Converter를 먼저 종료)
dotnet run --project Tests -c Release -- --isolated --app
```

## 라이선스

[MIT](LICENSE) · [외부 라이브러리 및 런타임 고지](THIRD-PARTY-NOTICES.txt)
