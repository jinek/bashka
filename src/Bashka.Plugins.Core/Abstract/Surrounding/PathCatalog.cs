using System.Diagnostics.CodeAnalysis;
using Bashka.Helpers;
using Bashka.Plugins.Core.Abstract.Data;
using Bashka.Plugins.Core.Scoping;
using Bashka.Plugins.Core.Worker.Schedulers;
using JetBrains.Annotations;
using PropertyChanged;

namespace Bashka.Plugins.Core.Abstract.Surrounding;

public abstract class PathCatalog : BaseObject, ICatalog
{
    private IEnumerable<Entry>? _children;
    private Task _currentPathLoadingTask = Task.CompletedTask;

    [AutoWire]
    [field: MaybeNull]
    // ReSharper disable once MemberCanBePrivate.Global Required by Autofac
    internal WorkerTaskFactory Worker
    {
        get;
        [UsedImplicitly]
        set
        {
            field = value;
            OnInitialized?.Invoke();
        }
    }

    public CatalogPath? CurrentPath { get; private set; }

    public virtual PathStyle PathStyle => PathStyle.Posix;

    [DependsOn(nameof(CurrentPath))] public virtual string Title => CurrentPath?.ToString() ?? string.Empty;

    public IEnumerable<Entry> Children => _children ?? [];

    public virtual async Task NavigateAsync(CatalogPath path)
    {
        await ChangePathAndPreloadAsync(CurrentPath?.Combine(path) ?? path);
    }

    public virtual bool CanNavigateBack => CurrentPath?.Parent is { IsEmpty: false };

    public virtual async Task NavigateBack()
    {
        await ChangePathAndPreloadAsync(CurrentPath?.Parent ?? throw new NavigationException());
    }

    private async Task ChangePathAndPreloadAsync(CatalogPath newPath)
    {
        // failure of the previous loading was thrown to its navigation already, the catalog must stay navigable
        await _currentPathLoadingTask.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing |
                                                     ConfigureAwaitOptions.ContinueOnCapturedContext);
        CurrentPath = newPath;
        RaiseCurrentPathChanged();
        await _currentPathLoadingTask;
    }

    private void RaiseCurrentPathChanged()
    {
        OnPropertyChanged(nameof(CurrentPath));
        StartLoadingChildren();
    }

    private void StartLoadingChildren()
    {
        //todo: F35896B1-7D8B-4E44-A6C4-367F8801EFE2 exceptions crossing dispatcher (ui tasks) somehow not hitting the dispatcher.Exception events 
        _children = null;

        _currentPathLoadingTask = Worker.StartNewWorkerTask(async (_, _, uiTaskFactory) =>
            {
                _children = (await GetChildrenInternal()).ToArray() /*we have to enumerate in this thread!*/;
                // Thread.Sleep(2000);

                // ReSharper disable once MethodSupportsCancellation
                await uiTaskFactory.StartNew(() => { OnPropertyChanged(nameof(Children)); });
            }, $"Loading children at {GetType()}");
    }

    public event Action? OnInitialized;

    protected abstract Task<IEnumerable<Entry>> GetChildrenInternal();
}