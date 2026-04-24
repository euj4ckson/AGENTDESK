namespace PCHomeAgent.Core.Configuration;

public sealed class VoiceSettings
{
    public bool Enabled { get; set; }

    public VoiceProviderType Provider { get; set; } = VoiceProviderType.WindowsSpeech;

    public string RecognitionCulture { get; set; } = "pt-BR";

    public List<string> WakePhrases { get; set; } = ["assistente"];

    public bool RequireWakePhrase { get; set; } = true;

    public double MinimumConfidence { get; set; } = 0.65;

    public bool ResponsesEnabled { get; set; } = true;

    public int ResponseVolume { get; set; } = 80;
}
