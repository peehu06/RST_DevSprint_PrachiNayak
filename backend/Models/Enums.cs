namespace ExamSphere.Api.Models;

public enum UserRole
{
    Administrator,
    Examiner,
    Student
}

public enum Difficulty
{
    Easy,
    Medium,
    Hard
}

public enum AttemptStatus
{
    Active,
    Submitted,
    AutoFinalized
}

public enum SubmissionMode
{
    Manual,
    Automatic
}

public enum BrowserActivityType
{
    TabHidden,
    WindowBlurred,
    FullscreenExited,
    CopyAttempted,
    PasteAttempted,
    ContextMenuOpened,
    WebcamFacePresent,
    WebcamNoFace,
    WebcamMultipleFaces,
    WebcamDisconnected
}
