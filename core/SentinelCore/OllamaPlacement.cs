namespace SentinelCore;

// Where Ollama keeps the model, on the one kind of machine where leaving it to Ollama goes wrong:
// an NVIDIA Jetson, whose GPU has no memory of its own and shares the board's 8 GB with
// everything else.
//
// Ollama decides how many layers go on the GPU from the free memory it sees at the moment it loads
// the model. On a dedicated GPU that number is steady; on a Jetson it is whatever the camera
// watchers, live viewers and the quick detector have left. The first real arrival on the Jetson
// (2026-12-02) found the model unloaded after an idle hour and reloaded it while two people were
// watching live: Ollama saw 4.6 GiB free, put 28 of 33 layers on the GPU and the rest on the CPU,
// and the gate alert took two minutes instead of twenty seconds.
//
// So on a Jetson, with Ollama on the same machine, every request asks for all layers on the GPU
// (num_gpu - Linux then moves idle memory to swap to make room, which costs far less than a slow
// CPU layer on every alert) and for the model to stay loaded for good, so it is loaded once - at
// startup, by OllamaModelProvisioner, while memory is free - and never reloaded under pressure.
// Detected rather than configured so that restoring a backup from another server can't turn it
// off. Everywhere else nothing changes: Ollama's own placement and Ollama:KeepAlive.
//
// Every request that touches the model - alerts, chat, the warm-up - must send the same num_gpu:
// Ollama reloads a model when a request's placement differs from the loaded copy's.
public static class OllamaPlacement
{
    // More layers than any model has; Ollama caps it at the model's own count.
    public const int AllLayers = 999;

    // A negative keep_alive keeps the model loaded until Ollama itself stops.
    public const string KeepLoaded = "-1m";

    private static readonly Lazy<bool> Detected = new(DetectJetson);

    public static bool RunningOnJetson => Detected.Value;

    public static bool DetectJetson()
    {
        try
        {
            if (File.Exists("/etc/nv_tegra_release")) return true;
            const string model = "/proc/device-tree/model";
            return File.Exists(model) && File.ReadAllText(model).Contains("Jetson", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    // Whether this machine's Ollama should hold the whole model on the GPU, permanently.
    public static bool PinToGpu(OllamaOptions options, bool onJetson) =>
        onJetson && OllamaModelProvisioner.OllamaIsLocal(options.BaseUrl);

    public static string KeepAlive(OllamaOptions options, bool pinned) => pinned ? KeepLoaded : options.KeepAlive;

    // Adds num_gpu to a request's options only when pinned: anywhere else Ollama's own placement
    // stays in charge, and a null num_gpu is not something to send it.
    public static Dictionary<string, object> WithPlacement(Dictionary<string, object> options, bool pinned)
    {
        if (pinned) options["num_gpu"] = AllLayers;
        return options;
    }
}
