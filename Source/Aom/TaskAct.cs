using System;
using System.Collections;
using System.Threading.Tasks;

namespace ChainView.Aom;

public class TaskAct
{
    public AmTask Task { get; }

    public IEnumerator Enumerator { get; }

    public TaskAct? Caller { get; }

    public TaskStatus Status { get; set; } = TaskStatus.Running;

    public object? Result { get; set; }

    public Exception? Error { get; set; }

    public object? Yielded { get; private set; }

    public object? ResumeValue { get; set; }

    public TaskAct(AmTask task, IEnumerator enumerator, TaskAct? caller = null)
    {
        Task = task;
        Enumerator = enumerator;
        Caller = caller;
    }

    public bool Step()
    {
        try
        {
            Status = TaskStatus.Running;
            if (!Enumerator.MoveNext())
            {
                // Status = TaskStatus.Done;
                Result = Enumerator.Current;
                return false;
            }
            Yielded = Enumerator.Current;
            // Status = TaskStatus.Waiting;
            return true;
        }
        catch (Exception ex)
        {
            // Status = TaskStatus.Error;
            Error = ex;
            return false;
        }
    }
}