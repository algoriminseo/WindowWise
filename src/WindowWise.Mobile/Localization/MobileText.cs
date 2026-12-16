using System.Globalization;
using Microsoft.Maui.Controls.Xaml;

namespace WindowWise.Mobile.Localization;

internal static class MobileText
{
    private static readonly Dictionary<string, (string English, string Korean)> Strings = new(StringComparer.Ordinal)
    {
        ["OneFile"] = ("{0} file", "파일 {0}개"),
        ["ManyFiles"] = ("{0} files", "파일 {0}개"),
        ["ReturnToApp"] = ("Return to WindowWise Drop.", "윈도우와이즈 드롭으로 돌아가세요."),
        ["SignedIn"] = ("Signed in", "로그인 완료"),
        ["ProductName"] = ("WindowWise Drop", "윈도우와이즈 드롭"),
        ["SignInIntro"] = ("Move files between your phone and PC.\nThey travel directly; nothing is stored on a server.", "휴대폰과 PC 사이에서 파일을 주고받으세요.\n전송한 파일은 서버에 저장되지 않습니다."),
        ["SignIn"] = ("Sign in", "로그인"),
        ["FinishSignIn"] = ("Finish signing in on the browser page", "브라우저에서 로그인을 완료하세요"),
        ["SignInHint"] = ("You'll sign in on a browser page, then come back here.", "브라우저에서 로그인한 뒤 이 화면으로 돌아오세요."),
        ["Connect"] = ("Connect to your PC", "PC에 연결"),
        ["EnterCodeHint"] = ("Open Drop on your PC and create a room.\nEnter the 20-character code below.", "PC에서 드롭을 열고 방을 만든 뒤\n아래에 20자리 코드를 입력하세요."),
        ["Or"] = ("or", "또는"),
        ["CreateRoom"] = ("＋  Create a room on this phone", "＋  이 휴대폰에서 방 만들기"),
        ["EnterCodeOnPc"] = ("Enter this code on your PC", "PC에 이 코드를 입력하세요"),
        ["TransferPrivacy"] = ("Files go directly between devices. Nothing is stored on a server.", "전송한 파일은 서버에 저장되지 않습니다."),
        ["JoinRoom"] = ("Join room", "방 참여"),
        ["Direct"] = ("Direct", "직접 연결"),
        ["YourPc"] = ("Your PC", "내 PC"),
        ["Connected"] = ("● Connected", "● 연결됨"),
        ["Send"] = ("↑  Send", "↑  보내기"),
        ["Receive"] = ("↓  Receive", "↓  받기"),
        ["AddFiles"] = ("Add photos or files", "사진 또는 파일 추가"),
        ["ShareHint"] = ("Only files you add are visible to your PC", "추가한 파일만 PC에서 볼 수 있습니다"),
        ["SharedFiles"] = ("Shared with PC", "PC에 공유한 파일"),
        ["VisibleToPc"] = ("Visible to your PC", "PC에 파일 공개"),
        ["VisibilityHint"] = ("Turn on so your PC can download these", "켜면 PC에서 이 파일을 받을 수 있습니다"),
        ["FilesOnPc"] = ("Files on your PC", "PC의 파일"),
        ["Files"] = ("files", "파일"),
        ["TimeLeft"] = ("left", "남은 시간"),
        ["Total"] = ("total", "전체 용량"),
        ["Next"] = ("Next", "다음"),
        ["Cancel"] = ("Cancel", "취소"),
        ["InvalidCode"] = ("Room codes use only 0–9 and A–F.", "방 코드는 숫자 0–9와 영문 A–F만 사용할 수 있습니다."),
        ["ConnectionTimeout"] = ("Timed out waiting for the PC.", "PC 연결 대기 시간이 초과됐습니다."),
        ["RoomNotFound"] = ("No room with that code. Check the code on your PC.", "해당 코드의 방을 찾을 수 없습니다. PC에서 코드를 확인하세요."),
        ["JoinFailed"] = ("Could not join the room ({0}).", "방에 참여할 수 없습니다 ({0})."),
        ["RelayFailed"] = ("Could not reach your PC directly or through the relay.", "직접 연결과 중계 연결 모두 PC에 연결할 수 없습니다."),
        ["RestartForSignIn"] = ("Your sign-in expired. Restart the app.", "로그인 세션이 만료됐습니다. 앱을 다시 실행하세요."),
        ["ConnectionFailed"] = ("Connection failed ({0})", "연결에 실패했습니다 ({0})"),
        ["ConnectingServer"] = ("Connecting to the server…", "서버에 연결하는 중…"),
        ["WaitingToJoin"] = ("Waiting for your PC to join…", "PC가 방에 참여하기를 기다리는 중…"),
        ["WaitingForPc"] = ("Waiting for your PC…", "PC 연결을 기다리는 중…"),
        ["ConnectingDirectly"] = ("Connecting directly…", "직접 연결을 시도하는 중…"),
        ["ConnectingThroughRelay"] = ("Direct path blocked. Connecting through the relay…", "직접 연결이 어려워 중계로 연결하는 중…"),
        ["Relay"] = ("Relay", "중계 연결"),
        ["PcDisconnected"] = ("Your PC disconnected.", "PC 연결이 끊겼습니다."),
        ["Disconnected"] = ("Disconnected", "연결 끊김"),
        ["Ok"] = ("OK", "확인"),
        ["LoadFailed"] = ("Could not load the PC's files ({0})", "PC의 파일을 불러올 수 없습니다 ({0})"),
        ["NothingShared"] = ("Nothing shared yet. Add files to the share list on your PC and start sharing.", "아직 공유된 파일이 없습니다. PC에서 파일을 추가하고 공유를 시작하세요."),
        ["SelectionCount"] = ("{0} of {1} selected", "{1}개 중 {0}개 선택"),
        ["SelectToReceive"] = ("Select files to receive", "받을 파일을 선택하세요"),
        ["ReceiveCount"] = ("↓  Receive {0} · {1}", "↓  {0} 받기 · {1}"),
        ["Receiving"] = ("Receiving", "받는 중"),
        ["ReceiveFailed"] = ("Download failed. {0}", "다운로드에 실패했습니다. {0}"),
        ["ReceiveCanceled"] = ("Canceled. Downloading the same file again continues where it stopped.", "취소했습니다. 같은 파일을 다시 받으면 중단된 부분부터 이어집니다."),
        ["SavedToDownloads"] = ("✓ Saved {0} to Downloads/WindowWise", "✓ Downloads/WindowWise에 {0} 저장 완료"),
        ["Retrying"] = ("Retrying…", "다시 시도하는 중…"),
        ["Sent"] = ("{0} · sent", "{0} · 전송 완료"),
        ["SendingToPc"] = ("PC is downloading · {0}%", "PC에서 받는 중 · {0}%"),
        ["TransferStopped"] = ("{0} · stopped", "{0} · 중단됨"),
        ["ByteProgress"] = ("{0} of {1}", "{1} 중 {0}"),
        ["Starting"] = ("Starting…", "시작하는 중…"),
        ["Seconds"] = ("{0} s", "{0}초"),
        ["Minutes"] = ("{0} min", "{0}분"),
        ["Hours"] = ("{0:0.0} h", "{0:0.0}시간"),
        ["AddFailed"] = ("Could not add files", "파일을 추가할 수 없습니다"),
        ["ShareStats"] = ("{0} · {1}", "{0} · {1}"),
        ["PcCanReceive"] = ("● Your PC can download these", "● PC에서 이 파일을 받을 수 있습니다"),
        ["FileBadge"] = ("FILE", "파일"),
        ["SignInCanceled"] = ("Sign-in was canceled.", "로그인이 취소됐습니다."),
        ["SignInFailed"] = ("Sign-in could not be completed.", "로그인을 완료할 수 없습니다."),
        ["SignInExpired"] = ("Your sign-in has expired. Sign in again.", "로그인 세션이 만료됐습니다. 다시 로그인하세요."),
        ["MissingState"] = ("The sign-in request is missing its state parameter.", "로그인 요청에 상태 정보가 없습니다."),
        ["SignInTimeout"] = ("Sign-in timed out.", "로그인 시간이 초과됐습니다."),
    };

    public static string Language => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ko" ? "ko" : "en";

    public static string T(string key, params object[] args)
    {
        var entry = Strings[key];
        string format = Language == "ko" ? entry.Korean : entry.English;
        return args.Length == 0 ? format : string.Format(CultureInfo.CurrentCulture, format, args);
    }

    public static string FileCount(int count) => T(count == 1 ? "OneFile" : "ManyFiles", count);
}

public sealed class TextExtension : IMarkupExtension
{
    public string Key { get; set; } = "";

    public object ProvideValue(IServiceProvider serviceProvider) => MobileText.T(Key);
}
