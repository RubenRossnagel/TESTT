namespace WebAPI.Services;

/// <summary>Pila de modales abiertos: Escape cierra solo el más reciente.</summary>
public sealed class ModalEscapeStack
{
    private readonly List<(Guid Id, Func<Task> Close)> _stack = [];

    public void Register(Guid id, Func<Task> close)
    {
        _stack.RemoveAll(x => x.Id == id);
        _stack.Add((id, close));
    }

    public void Unregister(Guid id) => _stack.RemoveAll(x => x.Id == id);

    public async Task TryCloseTopAsync()
    {
        if (_stack.Count == 0)
            return;
        var close = _stack[^1].Close;
        await close();
    }
}
