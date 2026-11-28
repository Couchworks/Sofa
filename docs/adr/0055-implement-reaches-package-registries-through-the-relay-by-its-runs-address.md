# Implement reaches package registries through the relay, by its Run's address

A Run of Implement, the own-branch Sandbox, may reach package registries as well as what ADR 0045 allows: npm's (`registry.npmjs.org`), NuGet's (`api.nuget.org`) and PyPI's (`pypi.org`, `files.pythonhosted.org`) by default, plus the hosts its Project lists. A Project's list holds exact host names, no wildcards, and only an Admin changes it. Read-only Sandboxes reach no registry.

The egress relay stays one per box, and still passes TLS on by the name the Worker asks for without opening it. A registry name now passes only from the address of a Run allowed to reach it. The relay's map is keyed by the Worker's address and the name together, while the vendor's API, GitHub and the Agent Gateway stay open to every Worker. Execution starts every Run's container, reads its address on the Workers' network, takes out any entry an ended Run left for that address, adds the address with its own hosts when it has any, reloads nginx and waits for the reload to take hold, and only then tells the container to go ahead. Every container waits for that go-ahead before it clones anything, as it already did while Execution checked a subscription's sign-in. When the Run ends, Execution takes the address out again. Reloading nginx keeps open connections, so no other Run is cut off. A Worker learns a registry's name at the relay through `--add-host` like every other name, so npm, NuGet and pip need no proxy settings.

The Worker image gains the .NET SDK beside Node, and Implement's Sandbox allows installing and building with them: `npm ci`, `npm install`, `dotnet restore`, `dotnet build`, `dotnet test` and `dotnet run`, beside the scripts ADR 0050 allows.

## Considered Options

- **The registries for every Worker, by name only**: no per-Run configuration, but every Run, and every Project's extra hosts, would be reachable from every container, read-only Runs included.
- **A relay or network per Project**: Projects kept apart by Docker itself, but a container and a network per Project for Execution to start, place and clean up, and a Project's own Runs would still all share it.
- **An HTTP proxy with credentials per Run** (`HTTPS_PROXY`) for the registries only: a Run proven by its credentials rather than its address, but a second proxy image beside nginx, and each package manager's own proxy settings to keep right.
- **A registry mirror run by Sofa**: downloads only, so nothing could be published through it, but a service to run, keep in step and keep from serving stale or poisoned packages.

## Consequences

- Registries accept uploads as well as downloads, and Implement can already run code that reads its own credentials (ADR 0050). An agent set on them could publish them in a package. This is accepted for Implement only. Read-only Runs keep ADR 0045's network.
- Installing packages runs their install scripts, which is more code the agent didn't write, run with what Implement holds.
- Docker can give an ended Run's address to the next container before Execution has taken it out, which is why every Run, read-only ones included, waits until its address is cleared. Execution also writes the relay's whole list again from its running Runs when it starts.
- The Worker image grows by the .NET SDK, close to a gigabyte.
- The relay now reloads while Runs use it, and a fresh nginx worker tried `host.docker.internal`'s IPv6 address first, which Docker Desktop names but the relay's network can't reach. The relay now passes the Agent Gateway's port on to the box's IPv4 address only.
- `StartRun` carries the hosts a Run may reach beyond the defaults, so Execution needs no call to Flow to learn a Project's list.
