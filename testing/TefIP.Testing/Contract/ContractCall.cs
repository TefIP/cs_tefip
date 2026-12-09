using System;
using System.Threading.Tasks;
using TefIP.Testing.Fakes;

namespace TefIP.Testing.Contract;

public sealed class ContractCall(string name, Action<FakeTransport> reply, Func<TefIPClient, Task> send)
{
    public string Name { get; } = name;

    public async Task<FakeTransport> RunAsync()
    {
        var transport = new FakeTransport();
        reply(transport);
        await send(Subject.Client(transport, username: "user", password: "secret")).ConfigureAwait(false);
        return transport;
    }

    public override string ToString() => Name;
}
