using System.Threading.Tasks;
using LLama;
using LLama.Common;
using LLama.Native;

namespace ChainView;

public class LLamaSharpUse
{
// Paths to the main model GGUF and the matching mmproj GGUF
    const string modelPath = @"models/Qwen3-VL-8B-Instruct-Q4_K_M.gguf";

    const string mmprojPath = @"models/mmproj-Qwen3-VL-8B-Instruct-F16.gguf";

    static async Task asdf()
    {
        var parameters = new ModelParams(modelPath)
        {
            ContextSize = 8192, // adjust for vision token overhead
            GpuLayerCount = 99, // or 0 for pure CPU
            // Seed = 1337
        };

        using var model = await LLamaWeights.LoadFromFileAsync(parameters);

        var mtmdParams = MtmdContextParams.Default();
// mtmdParams.UseGpu = true;   // if desired

        using var mtmd = await MtmdWeights.LoadFromFileAsync(mmprojPath, model, mtmdParams);
        using var context = model.CreateContext(parameters);

// Interactive or Batched executor that accepts the MTMD weights
        var executor = new InteractiveExecutor(context, mtmd);
// or: new BatchedExecutor(model, parameters, mtmd);
    }
}