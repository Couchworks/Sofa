# The Validation guide's screenshots reach the issue through GitHub's attachment upload, which the Report never waits on

The Validation guide lives in the Working Record and shows in full on the root Work Item's page. Showcase's Report on the Request's issue carries the guide's summary, the Preview's address, each check with its screenshot inline, and a link to the guide in Sofa. GitHub's REST API has no way to attach an image to a comment; the web editor and `gh` (from 2.103, `--attach`) post the file to GitHub's upload endpoint, `uploads.github.com/user-attachments/assets`, against the Repository, and reference the address it answers with. Intake does the same with the installation's token before it posts the Report, uploading each screenshot once and keeping its address by Contribution and file. An upload refused or failing leaves that check's screenshot out of the Report, which names it as seen in Sofa instead; the Report is posted all the same and never waits on an upload.

## Considered Options

- **The Report without images, linking to the guide**: nothing undocumented relied on, but a User reading the issue sees no screenshot without signing in to Sofa.
- **Screenshots committed to the Integration branch**, referenced from the Report: documented and lasting, but the Repository would carry files the change doesn't need, reaching the main branch with it.
- **Serving the screenshots publicly from Sofa**: no GitHub endpoint at all, but every Sofa would need a public address for them, and anyone with the link could see a private Repository's work.

## Consequences

- The endpoint is GitHub's own and undocumented, and `gh`'s source says it accepts tokens from only some GitHub Apps; whether it takes Sofa's installation token is checked on the trial Repositories in milestone 4a's first slice, and if it doesn't, Reports carry no images and that is a Known gap.
- Checked on 2026-12-04, before milestone 4a's first slice was built: the endpoint refuses the Sofa Couchworks installation's token. `POST uploads.github.com/user-attachments/assets` of a PNG against `Couchworks/sofa-trial-web`'s id answered 404 Not Found, with the token sent as `Bearer` and as `token`, while the same token, holding Contents, Issues and Pull requests: write, read the Repository. A 404 is how the endpoint refuses a token it won't take, as `gh`'s source says. So Showcase's Reports carry no images and name each screenshot as seen in Sofa, a Known gap until GitHub opens the endpoint to Apps.
- An uploaded image is visible to whoever can see the Repository's issues, as one a User pasted would be.
- Intake gains a GitHub call per screenshot on each Showcase.
