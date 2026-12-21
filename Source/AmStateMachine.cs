using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace ChainView;

public sealed class AmStateMachine : IDisposable
{
    /// <summary>
    /// continuous scanning cycles
    /// </summary>
    readonly Thread scanner;

    private readonly CancellationTokenSource cts = new();

    // private readonly BlockingCollection<ScanWorkItem> _inbox = new();

    public Dictionary<string, IoPort> PortInfos { get; } = new();

    public Dictionary<string, AmPort> Ports { get; } = new();

    public Dictionary<string, AmTransport> Transports { get; } = new();

    private readonly List<TaskAct> Tasks = new();

    public async Task RunScanLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var active = Ports.Values.Where(u => u.Started).ToList();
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
            for (int i = Tasks.Count - 1; i >= 0; i--)
                if (!Tasks[i].Step())
                    Tasks.RemoveAt(i);

            // write
            // await System.Threading.Tasks.Task.WhenAll(active.Select(u => u.ScanAsync(true)));
        }
    }

    public void Enqueue(TaskAct act) => Tasks.Add(act);

    private void EvaluateTriggers(AmPort port)
    {
        /* call each task’s triggers */
    }

    private readonly IDriverRegistry _drivers;
    // private readonly IScriptEngine _scripts;

    public AmStateMachine(AmStateMachine model, IDriverRegistry drivers)
    {
        // this.model = model;
        _drivers = drivers;
        // _scripts = scripts;

        scanner = new Thread(Run)
        {
            IsBackground = true,
            Name = "ScanCycle"
        };
        scanner.Start();
    }

    // public void Post(ScanWorkItem item) => _inbox.Add(item); // from other threads

    private void Run()
    {
        // optional: set thread priority / affinity here if required
        while (!cts.IsCancellationRequested)
        {
            // 1. drain any external work (config changes, forced scans, etc.)
            // while (_inbox.TryTake(out var item))
            //     item.Execute(this);

            // 2. one scan
            var tree = ExecuteScan();

            // 3. publish (non-blocking)
            StateTreeReady?.Invoke(this, tree);

            // 4. wait for next period (or be woken early)
            // if (!_periodEvent.Wait(_period, _cts.Token))
            //     break;
        }
    }

    private AmStateMachine ExecuteScan()
    {
        // ----- 1. Read phase -----
        // Snapshot inputs from every bound driver into the model.
        // Drivers themselves stay on their own threads; they only
        // provide a consistent snapshot via a lock-free or channel-based read.
        // _model.ReadInputs(_drivers);

        // ----- 2. Execute phase -----
        // Run every active task / script to the next await/yield point.
        // Scripts (Jint or Roslyn) see the freshly-read inputs and
        // may schedule output changes.
        // foreach (var task in _model.ActiveTasks)
        //     task.MoveNext();          // or scriptEngine.Step(task)

        // ----- 3. Write phase -----
        // Push the output image that the tasks produced back to the drivers.
        // _model.WriteOutputs(_drivers);

        // Build the immutable tree that AmManager will poll / receive.
        // return _model.ToStateTree();
        return null;
    }

    public void Dispose()
    {
        throw new NotImplementedException();
    }

    public event EventHandler<AmStateMachine>? StateTreeReady;
}