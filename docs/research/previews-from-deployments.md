# Finding Previews through GitHub Deployments

How Sofa, as a GitHub App, can learn where a Preview (a hosted build of a branch or pull request) lives for a given branch or commit, and reach it with a headless browser. Researched 2026-12-04 against first-party docs and source.

## Summary

- A GitHub **deployment** carries `ref`, `sha` and `environment`. Its **deployment statuses** carry `state` and `environment_url`, which is the Preview's address. Reading them needs the App's **Deployments: read** permission. The `deployment` and `deployment_status` webhooks need the same permission.
- A deployment has **no pull request field**. You match it to a PR through `sha` and `ref`, for example by listing deployments with `?sha=` or `?ref=`, or by calling "list pull requests associated with a commit".
- **Vercel** and **Render** use the Deployments API, and **wrangler-action** does too when given a GitHub token. Neither the **Netlify** docs nor the **Cloudflare Pages Git integration** docs mention it; they report through commit statuses, check runs and comments. **GitHub Pages** allows one site per repo, and its own PR-preview feature is not public.
- For a static repo, the simplest route that yields an `environment_url` is Cloudflare via `wrangler-action` plus `gitHubToken`, or any deploy step inside a job that declares `environment: { name, url }`.
- **Vercel previews sit behind a login by default**, and a screenshotter needs a bypass secret. Cloudflare and Netlify previews are public by default.

## 1. GitHub Deployments API and webhooks

**Deployment fields** (`POST /repos/{owner}/{repo}/deployments`), source: https://docs.github.com/en/rest/deployments/deployments
- `ref` (required): a branch, tag or SHA. The response also carries the resolved `sha`.
- `task` defaults to `deploy`. `environment` defaults to `production`.
- `auto_merge` defaults to `true`: GitHub tries to merge the default branch into a ref that is behind it. Use `false` for Previews.
- `required_contexts`: omitting it checks every unique status context, and `[]` skips the check.
- `transient_environment` defaults to `false`. `production_environment` defaults to true only when the environment is `production`.
- `payload` is free-form.
- The response includes `id`, `sha`, `ref`, `environment`, `original_environment`, `creator`, `statuses_url`, `transient_environment`, `production_environment` and `performed_via_github_app`.
- **List** filters: `sha`, `ref`, `task`, `environment`, with `per_page` up to 100.

**Deployment status fields** (`POST .../deployments/{id}/statuses`), source: https://docs.github.com/en/rest/deployments/statuses
- `state` (required): `error`, `failure`, `inactive`, `in_progress`, `queued`, `pending` or `success`.
- `environment_url`: "The URL for accessing the environment". This is the Preview URL.
- `log_url` replaces `target_url` and also sets it. `description` is at most 140 characters.
- `environment`: when omitted, it is taken from the previous status, or else from the deployment.
- `auto_inactive` defaults to `true`. It marks earlier `success` deployments to the same environment as `inactive`, but only those that are non-transient and non-production.
- Setting a transient deployment to `inactive` shows it as "destroyed".

**GitHub App permissions**, source: https://docs.github.com/en/rest/authentication/permissions-required-for-github-apps
- Deployments **read**: list and get deployments, and list and get statuses.
- Deployments **write**: create and delete deployments, create statuses, `pending_deployments` and `deployment_protection_rule`.

**Webhooks**, source: https://docs.github.com/en/webhooks/webhook-events-and-payloads
- `deployment` ("A deployment was created"). Payload: `deployment`, `workflow`, `workflow_run`.
- `deployment_status` ("A new deployment status was created"). Payload: `deployment`, `deployment_status` (which holds `state`, `environment_url` and so on), `check_run`, `workflow`, `workflow_run`.
- Both events need "at least read-level access for the 'Deployments' repository permission".
- "A webhook event is not fired for deployment statuses with an inactive state."
- Two related events exist for Apps only, under the same permission:
  - `deployment_review`: `requested`, `approved`, `rejected`.
  - `deployment_protection_rule`: carries `environment`, `sha`, `ref`, `deployment_callback_url` and `pull_requests`.
- "Deployments created with a commit SHA may not have a Git ref." Source: https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows

**Mapping a deployment to a branch, commit or PR**
- The deployment object holds `ref` and `sha` but no PR number (field list above). To answer "the Preview for commit X", list deployments with `?sha=X`. Then take the newest one whose latest status is `success` and read its `environment_url`.
- Commit to PR: "List pull requests associated with a commit" returns open and merged PRs for a commit that is not on the default branch, and accepts a branch name as `commit_sha`. Source: https://docs.github.com/en/rest/commits/commits
- `ref` is whatever the creator passed. wrangler-action passes the **branch name** (`GITHUB_HEAD_REF || GITHUB_REF_NAME`), so `sha` is the head that branch had at creation time. Source: https://github.com/cloudflare/wrangler-action/blob/main/src/service/github.ts
- A deployment created by a `pull_request` workflow job has the PR's merge commit as its `sha`, not the head. See "Couldn't confirm".

**A workflow job creates deployments implicitly.** Source: https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax
- `jobs.<id>.environment` takes `name` and `url`. "The URL maps to `environment_url` in the deployments API." `url` can be an expression that uses step outputs, and `name` can be an expression such as `${{ github.ref_name }}`.
- `deployment: false` uses the environment's secrets without creating a deployment object, so by default a deployment is created.

## 2. Do preview hosts create GitHub deployments?

| Host | Creates GitHub deployment + `environment_url`? | Environment name | Source |
|---|---|---|---|
| Vercel (GitHub integration) | Yes. "uses GitHub's Deployments API". Its App asks for Deployments R/W "to synchronize deployment status". It also posts a PR comment with the URL, can turn `deployment_status` events off per project, and sends `repository_dispatch` events such as `vercel.deployment.success` with `client_payload.url` | Vercel's environments are "Preview" and "Production". The exact GitHub environment string is unconfirmed (see below) | https://vercel.com/docs/git/vercel-for-github, https://vercel.com/docs/deployments/environments |
| Netlify Deploy Previews | Not documented. Docs describe a "Deploy Preview status" on the PR and an optional comment. A Netlify forum thread treats GitHub Deployments as an open feature request. URL: `deploy-preview-<PR>--<site>.netlify.app` | n/a | https://docs.netlify.com/site-deploys/deploy-previews/, https://answers.netlify.com/t/deploy-preview-as-deployment-environments-on-github/93131 |
| Cloudflare Pages (Git integration) | Not documented. Docs mention only GitHub **check runs** and a preview URL per PR. URLs: `<hash>.<project>.pages.dev` and branch alias `<branch>.<project>.pages.dev` | n/a | https://developers.cloudflare.com/pages/configuration/git-integration/github-integration/, https://developers.cloudflare.com/pages/configuration/preview-deployments/ |
| Cloudflare `wrangler-action` (`pages deploy`) | Yes, when `gitHubToken` is set and the job has `deployments: write`. It creates the deployment (`auto_merge: false`, `required_contexts: []`, `description: "Cloudflare Pages"`), then one `success` status with `environment_url` = deployment URL, `log_url` = Cloudflare dashboard and `auto_inactive: false` | Wrangler's Pages environment, `preview` or `production` | https://github.com/cloudflare/wrangler-action, https://github.com/cloudflare/wrangler-action/blob/main/src/service/github.ts |
| GitHub Pages (`actions/deploy-pages`) | Yes, through the job's `environment: { name: github-pages, url: steps.deployment.outputs.page_url }` | `github-pages` ("The default environment") | https://docs.github.com/en/pages/getting-started-with-github-pages/using-custom-workflows-with-github-pages |
| Render | Yes for service previews: "preview instances are represented as deployments associated with your PR" on GitHub. Each preview gets its own `onrender.com` URL. Preview *environments* (Blueprints) need a Pro workspace | Unconfirmed | https://render.com/docs/service-previews, https://render.com/docs/preview-environments |

**GitHub Pages limits for previews**
- "Maximum of one pages site per repository." Source: https://docs.github.com/en/pages/getting-started-with-github-pages/what-is-github-pages
- `deploy-pages` has a `preview` input for PR previews, but it is "only in alpha currently and is not available to the public". The deployment "should target the `github-pages` environment". Source: https://github.com/actions/deploy-pages
- PR previews on Pages therefore use subpaths of the one site, as `rossjrw/pr-preview-action` does (section 3).

## 3. Simplest per-branch or per-PR Previews for a static (Vite) repo

**Option A: Cloudflare Pages Direct Upload through `wrangler-action`** (recommended for getting a deployment with `environment_url` and no hand-written API calls)
- Workflow: `cloudflare/wrangler-action@v4` with `command: pages deploy dist --project-name=<p> --branch=<branch>`, plus `apiToken`, `accountId` and `gitHubToken: ${{ secrets.GITHUB_TOKEN }}`. Grant the job `contents: read` and `deployments: write`. Outputs: `deployment-url` and `pages-deployment-alias-url`. Sources: https://developers.cloudflare.com/pages/how-to/use-direct-upload-with-continuous-integration/, https://github.com/cloudflare/wrangler-action
- Without `--branch` the deploy goes to production. With `--branch=<name>` it is a preview, and Wrangler detects the branch inside a Git workspace. Alias: `<branch>.<project>.pages.dev`. Create the project once with `wrangler pages project create` (`--production-branch`). A Direct Upload project "cannot switch to Git integration later". Sources: https://developers.cloudflare.com/pages/get-started/direct-upload/, https://developers.cloudflare.com/workers/wrangler/commands/pages/
- Credentials:
  - A Cloudflare account.
  - An API token with *Account, Cloudflare Pages, Edit*.
  - The account ID.
  - Repo secrets `CLOUDFLARE_API_TOKEN` and `CLOUDFLARE_ACCOUNT_ID`.
  - Source: https://developers.cloudflare.com/pages/how-to/use-direct-upload-with-continuous-integration/
- Free tier: 500 builds/month, 1 concurrent build, 20,000 files per site, 25 MiB per asset, 100 projects per account. Source: https://developers.cloudflare.com/pages/platform/limits/
- Static asset requests "are free and unlimited". Source: https://developers.cloudflare.com/pages/functions/pricing/
- Caveat: Cloudflare now says "For new static asset deployments, use Workers Static Assets". Source: https://developers.cloudflare.com/pages/get-started/direct-upload/
  - Workers' equivalent is `wrangler versions upload --preview-alias <alias>`, giving `<alias>-<worker>.<subdomain>.workers.dev`.
  - Aliases use lowercase letters, digits and dashes, and alias plus worker name must fit in 63 characters.
  - Only the 1000 most recent aliases are kept.
  - Source: https://developers.cloudflare.com/workers/configuration/previews/
  - wrangler-action's GitHub deployment code runs only for Pages output, so on Workers the job would declare `environment: { name, url }` itself.

**Option B: GitHub Pages subpaths with `rossjrw/pr-preview-action`.** Source: https://github.com/rossjrw/pr-preview-action
- It commits each PR build to the `gh-pages` branch under `pr-preview/pr-<N>/`. The URL is `https://<owner>.github.io/<repo>/pr-preview/pr-<N>/`.
- Pages must be set to deploy **from a branch**. The "GitHub Actions" source "does not work with this action".
- It needs workflow "Read and write permissions". It posts a sticky PR comment and outputs `preview-url`.
- It removes the preview when the PR is closed, provided `closed` is in the workflow's triggers. It does not support fork PRs.
- Its README does not say it creates a GitHub deployment. It only polls the Deployments API. A job-level `environment: { name: pr-<N>, url: <preview-url> }` would supply one.
- A Vite app also needs its `base` set to the subpath.
- Accounts: GitHub only. Pages limits: 1 GB site, a soft 100 GB/month bandwidth, a soft 10 builds/hour, and a 10-minute deploy timeout. Source: https://docs.github.com/en/pages/getting-started-with-github-pages/github-pages-limits
- With one site shared by all previews, every PR's build goes into the same 1 GB.

**Either option:** any deploy step can put its URL in `jobs.<id>.environment.url`, and Actions then creates the deployment and its `success` status with that `environment_url`. Source: https://docs.github.com/en/actions/reference/workflows-and-actions/workflow-syntax

## 4. Environments and protection

Source unless noted: https://docs.github.com/en/actions/reference/workflows-and-actions/deployments-and-environments

**Protection rules**
- Required reviewers: up to six users or teams, and one approval is enough. Self-review can be prevented.
- Wait timer: 1 to 43,200 minutes.
- Deployment branches and tags:
  - "No restriction".
  - "Protected branches only".
  - "Selected branches and tags" by name pattern.
- So deploying a non-default branch is allowed unless the environment restricts branches. With "No restriction", any branch may deploy.
- Admins may bypass rules, which can be turned off per environment.
- Custom deployment protection rules (backed by GitHub Apps) are in public preview.

**Plans**
- On Free, Pro and Team, required reviewers, wait timers and custom rules work only in **public** repos.
- Branch and tag policies in private repos need Pro or Team.
- On Free, environment secrets are public-repo only.

**Creating environments**
- A workflow that references a missing environment creates it, with no protection rules.
- Names are at most 255 characters, unique within the repo, and case-insensitive.
- Only admins can configure environments. Source: https://docs.github.com/en/actions/how-tos/deploy/configure-and-manage-deployments/manage-environments

**Can a GitHub App write deployments itself?**
- Yes, with **Deployments: write**: create a deployment, create statuses (`environment_url` included) and delete. Source: https://docs.github.com/en/rest/authentication/permissions-required-for-github-apps
- The same permission approves or rejects runs waiting on reviewers (`pending_deployments`) and answers custom protection rules (`deployment_protection_rule`).
- Vercel's App asks for Deployments R/W for exactly this. Source: https://vercel.com/docs/git/vercel-for-github

## 5. Are Previews public?

**Vercel: behind a login by default.** Source: https://vercel.com/docs/deployments/environments
- "New projects start with Standard Protection and Vercel Authentication, unless your team has set a different default". Visitors to a preview "must log in with a Vercel account".
- Headless access goes through **Protection Bypass for Automation**, available on all plans. Source: https://vercel.com/docs/deployment-protection/methods-to-bypass-deployment-protection/protection-bypass-automation
  - Send header (or query parameter) `x-vercel-protection-bypass: <secret>`.
  - Add `x-vercel-set-bypass-cookie: true` so that follow-up browser requests carry a cookie.
  - The secret is per project, is exposed to builds as `VERCEL_AUTOMATION_BYPASS_SECRET`, and regenerating it breaks earlier deployments' copy.
  - Vercel also documents shareable links and an MCP tool that makes a temporary link for Playwright.
- Password Protection costs extra on Pro and is unavailable on Hobby. Source: https://vercel.com/docs/deployment-protection

**Cloudflare: public by default.**
- Pages: "By default, these deployment URLs are public." "Enable access policy" limits previews to your Cloudflare account through Cloudflare Access. It does not cover `*.pages.dev` production or custom domains. Source: https://developers.cloudflare.com/pages/configuration/preview-deployments/
- Workers previews: "the URL is public", and they can be gated with Cloudflare Access. Source: https://developers.cloudflare.com/workers/configuration/previews/

**Netlify:** previews get `X-Robots-Tag: noindex`, and you can add password protection or project visibility. The docs do not state the default explicitly. Source: https://docs.netlify.com/site-deploys/deploy-previews/

**GitHub Pages and `pr-preview-action` subpaths** are served from the repo's Pages site. Whether they are public depends on the Pages visibility settings; see "Couldn't confirm".

**What this means for Sofa:** a Repository on Vercel needs a bypass secret configured in Sofa. Cloudflare, Netlify and public Pages previews can be screenshotted directly unless Access or a password is turned on.

## Couldn't confirm

- **Vercel's exact GitHub environment string** (believed to be `Preview` or `Preview – <project>`, and `Production – <project>`). No Vercel doc names it.
- **Whether Netlify or Cloudflare Pages' Git integration create GitHub deployments today.** Their docs mention only statuses, checks and comments.
- **Render's GitHub environment name** and preview URL pattern.
- **Whether a deployment created by a `pull_request`-triggered job records the merge commit SHA or the PR head SHA.** The docs read do not say, and this matters when matching by `sha`.
- **Whether environment branch policies and required reviewers also gate deployments created directly through the REST API**, rather than through Actions jobs. The docs read describe them in the Actions context only.
- **Whether a GitHub Pages site from a private repo is public on Free, Pro and Team plans**, and which plans allow Pages for private repos. The pages read did not say.
- **Whether `deployment` and `deployment_status` events from App-created deployments trigger Actions workflows**, as opposed to webhooks. Not stated.
- **Whether Cloudflare Pages Direct Upload deployments count toward the 500 builds/month limit.** Not stated on the limits page.
- **Netlify's default preview visibility** (public versus restricted) on new plans.
