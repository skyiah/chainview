using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ChainView.Aom;

public class AmRuntime
{
    public Dictionary<string, AmBranch> Units { get; } = new();
    private readonly List<TaskAct> _acts = new();

    public async Task RunScanLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var active = Units.Values.Where(u => u.Started).ToList();
            if (active.Count == 0)
            {
                await Task.Delay(50, ct);
                continue;
            }

            // read
            await Task.WhenAll(active.Select(u => u.ScanAsync(false)));

            // triggers
            foreach (var u in active)
                EvaluateTriggers(u);

            // advance all running tasks one step
            for (int i = _acts.Count - 1; i >= 0; i--)
                if (!_acts[i].Step())
                    _acts.RemoveAt(i);

            // write
            await Task.WhenAll(active.Select(u => u.ScanAsync(true)));
        }
    }

    public void Enqueue(TaskAct act) => _acts.Add(act);

    private void EvaluateTriggers(AmBranch branch)
    {
        /* call each task’s triggers */
    }
}