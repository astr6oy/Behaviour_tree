namespace BehaviourTree
{
    /// <summary>
    /// 로거 추상화. 플랫폼별 구현 분리.
    /// Unity: Debug.Log 래핑, 서버: 파일 로깅, 테스트: Mock 로거.
    /// </summary>
    public interface IBTLogger
    {
        void Log(string tag, string message);
        void LogWarning(string tag, string message);
        void LogError(string tag, string message);
    }

    /// <summary>Null Object 패턴. 로거 미설정 시 안전하게 무시.</summary>
    public class NullBTLogger : IBTLogger
    {
        public static readonly NullBTLogger Instance = new NullBTLogger();

        public void Log(string tag, string message) { }
        public void LogWarning(string tag, string message) { }
        public void LogError(string tag, string message) { }
    }

    /// <summary>
    /// 정적 로거 파사드. 전역 접근 제공하면서 DIP 준수.
    /// 사용법: 앱 시작 시 BTLogger.SetLogger(new MyLogger()) 호출.
    /// 테스트: SetLogger(mockLogger) → 테스트 → ResetLogger().
    /// </summary>
    public static class BTLogger
    {
        static IBTLogger s_logger = NullBTLogger.Instance;

        /// <summary>로거 교체. null 전달 시 NullBTLogger로 안전하게 폴백.</summary>
        public static void SetLogger(IBTLogger logger)
        {
            s_logger = logger ?? NullBTLogger.Instance;
        }

        /// <summary>테스트에서 로그 검증용.</summary>
        public static IBTLogger GetLogger()
        {
            return s_logger;
        }

        /// <summary>테스트 종료 후 상태 복원용.</summary>
        public static void ResetLogger()
        {
            s_logger = NullBTLogger.Instance;
        }

        public static void Log(string tag, string message)
        {
            s_logger.Log(tag, message);
        }

        public static void LogWarning(string tag, string message)
        {
            s_logger.LogWarning(tag, message);
        }

        public static void LogError(string tag, string message)
        {
            s_logger.LogError(tag, message);
        }
    }

    /// <summary>개발/테스트용 콘솔 출력 로거. 프로덕션에서는 플랫폼 네이티브 로거 사용 권장.</summary>
    public class ConsoleBTLogger : IBTLogger
    {
        public void Log(string tag, string message)
        {
            System.Console.WriteLine($"[{tag}] {message}");
        }

        public void LogWarning(string tag, string message)
        {
            System.Console.WriteLine($"[{tag}] WARNING: {message}");
        }

        public void LogError(string tag, string message)
        {
            System.Console.WriteLine($"[{tag}] ERROR: {message}");
        }
    }
}
