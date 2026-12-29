namespace RopeParison.Protocol;

public sealed class SubmissionNotFoundException : InvalidOperationException
{
    public SubmissionNotFoundException() : base("The submission no longer exists.") { }
}

public sealed class SubmissionTargetMismatchException : InvalidOperationException
{
    public SubmissionTargetMismatchException() : base("The submission does not belong to the selected rope.") { }
}
