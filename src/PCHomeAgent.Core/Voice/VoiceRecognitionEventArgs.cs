namespace PCHomeAgent.Core.Voice;

public sealed class VoiceRecognitionEventArgs : EventArgs
{
    public VoiceRecognitionEventArgs(string text, double confidence, DateTimeOffset recognizedAt)
    {
        Text = text;
        Confidence = confidence;
        RecognizedAt = recognizedAt;
    }

    public string Text { get; }

    public double Confidence { get; }

    public DateTimeOffset RecognizedAt { get; }
}
