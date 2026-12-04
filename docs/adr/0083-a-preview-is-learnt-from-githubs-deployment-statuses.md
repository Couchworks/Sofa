# A Preview is learnt from GitHub's deployment statuses

A Preview is built and hosted by the Project's own pipeline, and Sofa only learns where it is. Sofa learns it from GitHub's deployments. A Project names the GitHub environment its Previews deploy to, `preview` by default, and none for a Project without Previews. The Preview of a branch is the deployment to that environment whose `sha` is the branch's head commit, and its address is the `environment_url` of that deployment's latest `success` status. A latest status of `failure` or `error` means the Preview of that commit failed. The GitHub Connection serves the Previews Provider, so Sofa's GitHub App gains the Deployments: read permission and the `deployment_status` event. Code hears each status, keeps the latest per Repository, environment and commit, and tells Flow when the Preview of a branch Flow follows is ready or has failed. Code reads the deployments of a commit from GitHub when a Work Item starts waiting for its Preview, in case the status came before Flow asked.

Deployments are matched by commit and never by pull request, because a deployment names no pull request. A Preview must deploy the branch's own head. The demo's workflow deploys on `push` to `sofa/**`, because a `pull_request` job's deployment may record the merge commit instead, which docs/research/previews-from-deployments.md couldn't confirm either way.

## Considered Options

- **A URL template per Project**, such as `https://{branch}.sofa-trial-web.pages.dev`: it needs no permission and works with any host, but Sofa couldn't tell whether the Preview is built yet, or built at the commit Showcase judges.
- **Both, with the template as a fallback**: it covers hosts that report no deployment, Netlify and the Cloudflare Pages Git integration among them, but it is two ways of learning one thing before any Project needs the second.
- **Commit statuses or check runs**, which those hosts do report: their target URL is often the host's build log rather than the Preview, and their names differ per host.

## Consequences

- The Couchworks installation's owner approves the new permission once; until then no Preview is ever ready.
- A host that reports no GitHub deployment gives no Preview, unless the Project's own workflow declares `environment: { name, url }` around its deploy.
- A host that marks earlier deployments to the same environment `inactive` sends no webhook for it (GitHub fires none for `inactive`); Sofa keeps the last `success` it heard for a commit, so a Preview another branch's deploy replaced still counts as ready.
- Previews behind a sign-in, such as Vercel's default protection, are learnt but can't be screenshotted until a Project can hand Sofa a bypass secret.
