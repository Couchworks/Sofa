# The root's branch is the Integration branch, split or not, and Validate ends the Flow

Every Request has an Integration branch, with a Preview of its own: its root Work Item's branch, `sofa/<root key>`. A split root's is the branch Code makes for the Split (ADR 0060); an unsplit root's is the branch its Builder works on, as it is now. Either way one pull request goes from it to the main branch, and Showcase, Validation, Blocks between Requests and Stacks all deal with that branch and that pull request, never with a child's. So a root's pull request that no longer merges into the main branch goes to its Integrator, split or not (ADR 0066), and an unsplit root no longer waits for a User's Resolve.

The Flow ends with two new Phases after Integrate: Showcase (ADR 0084) and Validate. Like Integrate (ADR 0066), both are entered only by the root, and only when its work is all on its Integration branch: an unsplit root after Review, a split root when Integrate has taken its last child. Showcase is skipped when the Project names no Preview environment (ADR 0083), and taken again whenever the Integration branch's head moves while the root waits after it. Validate has no Runs and no Gate of its own: the root waits there by its Validation mode, and Validation happens there.

## Considered Options

- **An Integration branch of its own for every Request**, an unsplit root opening its pull request into it: one shape for every Request, but an extra branch and an extra merge for the common case, with nothing gained.
- **Validation as a state of the Request outside the Flow**: no Phase without Runs, but what the root waits for would show nowhere a User already looks, and a Project couldn't see it in its Flow.
- **Showcase on each child**: a guide per piece, but a child has no Preview of its own until it is merged, and a User judges the Request as a whole.

## Consequences

- Showcase comes with milestone 4a and Validate with 4b; in between, the root waits after Showcase for a User's merge on GitHub, as it waits for one now.
- Existing Projects get Showcase, with the Showcaser, when Flow starts, as milestone 3b's got Integrate; Showcase's Gate is Auto. Validate joins a Project's Flow with milestone 4b, when it first does something (ADR 0091).
- A root waits in Showcase for its Preview, and in Validate for its Validation, so both show on its page and in the Inbox.
- A split root no longer waits for its pull request in Integrate but in Showcase or Validate.
