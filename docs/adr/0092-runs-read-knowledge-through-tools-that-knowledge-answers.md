# Runs read Knowledge through tools that Knowledge answers from the main branch's head

A Project keeps Knowledge once a User sets its Knowledge binding in its settings: a Repository the Project's Connection reaches, a decisions folder and a glossary file, filled in as its code Repository, `docs/adr/` and `CONTEXT.md`. A Project has none until a User sets it. Flow keeps the binding with the Project's others (ADR 0030) and carries it in `ProjectBound`; Knowledge keeps a copy, as Intake does (ADR 0034).

The Agent Gateway serves every Run three more tools, in every Sandbox, which Knowledge answers over HTTP:

- `read_glossary`: the glossary file as it is.
- `list_decisions`: each decision's number, title and whether it is superseded.
- `read_decision(number)`: one decision's file.

Knowledge reads the binding's Repository at the head of its main branch, through a token from Connections, and keeps what it read under that head's commit; a push to the main branch, heard as `GitHubEventReceived`, makes the next read fetch again. For a Project with no binding, each tool answers that the Project keeps no Knowledge. The Brief names the tools when the Project has a binding, and Spec's, Plan's and Review's instructions ask the Agent to follow what is decided and to use the glossary's Terms.

A decision is a Markdown file in the decisions folder named `NNNN-slug.md`, numbered from 0001, its title its first heading; one superseded carries the line `Superseded by ADR NNNN.` under that heading. The glossary is a file of `**Term**:` entries, each its definition on the next line and an optional `_Avoid_:` line, under `###` sections, as Sofa's own `CONTEXT.md` is.

## Considered Options

- **The glossary and the decisions' titles in the Brief**: no tools, but Flow would read Knowledge to build every Brief, and every Run would carry the whole glossary whether it needs it or not.
- **Agents reading their clone**: nothing to build, but only where the Knowledge Repository is one the Run clones, at the commit it cloned, so a decision Published during the Run would be missed, and a read-only Run of another Repository couldn't read it at all.
- **A search tool** (`search_knowledge`, as `docs/providers.md` sketched): useful once Knowledge is large or lives in Confluence; a Repository's list of titles is enough until then.

## Consequences

- Knowledge reads GitHub once per head of the main branch, not once per call, which the Known gap *A GitHub call per read* warns against.
- A Knowledge Provider for Confluence (milestone 6) answers the same three tools; what it keeps is its own.
- `docs/providers.md`'s `IKnowledgeReader` becomes these three reads.
