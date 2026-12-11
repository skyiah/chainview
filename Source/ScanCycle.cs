using System;
using System.Collections.Concurrent;
using System.Threading;
using ChainView.Aom;

namespace ChainView;

public sealed class ScanCycle : IDisposable
{
    private readonly Thread _thread;
    private readonly CancellationTokenSource _cts = new();
    // private readonly BlockingCollection<ScanWorkItem> _inbox = new();

    // single-threaded world
    private readonly StateMachineModel _model;
    private readonly IDriverRegistry _drivers;
    // private readonly IScriptEngine _scripts;

    public ScanCycle(StateMachineModel model, IDriverRegistry drivers)
    {
        _model = model;
        _drivers = drivers;
        // _scripts = scripts;

        _thread = new Thread(Run) { IsBackground = true, Name = "ScanCycle" };
        _thread.Start();
    }

    // public void Post(ScanWorkItem item) => _inbox.Add(item); // from other threads

    private void Run()
    {
        // optional: set thread priority / affinity here if required
        while (!_cts.IsCancellationRequested)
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

    private StateTree ExecuteScan()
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

    public event EventHandler<StateTree>? StateTreeReady;
}