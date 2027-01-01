# EC2 deployment

## Local demo

The frontend is a Next.js app using Tailwind CSS, TanStack Query, and Axios. The
homepage is the selected service company's website, using its name, tagline,
description, catalog, hours, and policies from the backend. The demo toolbar
switches the whole website between companies. A bottom-right concierge widget
opens automatically on each visit and can be minimized and reopened. Each company
has a separate saved conversation, price list, and schedule; the widget includes
an estimate and confirmation view.

The route entry in `frontend/src/app/page.tsx` is a Server Component. Its
interactive composition and website sections live in
`frontend/src/components/company-website`, while the floating chat and booking
details live in `frontend/src/components/concierge`. The
`frontend/src/hooks/use-booking-concierge.ts` hook owns TanStack Query requests,
mutations, company selection, and saved conversation state. Axios and shared API
types remain in `frontend/src/lib/api.ts`.

Styling is Tailwind-first: shared utility class strings live in
`frontend/src/components/ui/classes.ts`. Complex artwork, navigation
pseudo-elements, widget sizing, and message bubble styles use colocated CSS
Modules. `frontend/src/app/globals.css` contains only the Tailwind theme, shared
animation definitions, and global accessibility/base styles.

From `backend/BookingConcierge.Api/src/BookingConcierge.Api`, run:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --no-launch-profile --urls http://127.0.0.1:5055
```

From `frontend`, run `npm ci` and then `npm run dev`. Open
<http://127.0.0.1:3000>. The frontend proxies `/api` to
<http://127.0.0.1:5055> by default; set `API_BASE_URL` to use a different backend.
Configure `OpenAI:ApiKey` with .NET user-secrets in the API project and restart it
to enable AI replies. Without a key, company information remains available and
the chat displays connection guidance rather than simulated responses.

Use `npm run typecheck` and `npm run build` from `frontend` to validate changes.
All bookings are demo-only and require the confirmation button.

The home page links to a public demo dashboard for the selected company. It shows
the latest saved estimate per conversation (without answers or messages) and
confirmed bookings, and allows visitors to add services and questions and edit
company details, hours, and policies. Changes persist in SQLite across restarts.
**There is no dashboard authentication: anyone with access to the site can view
this information and change it.** Do not use real customer or business data, or
deploy this demo publicly if those capabilities are not acceptable. The seeded
companies are created only when the company database is empty.

Demo service photographs are illustrative stock images from Unsplash, used under
the [Unsplash License](https://unsplash.com/license): [dog bath by Zak Neilson](https://unsplash.com/photos/brown-dachshund-in-white-bathtub-nNB8h2xG3Z0),
[dog grooming by Buddy AN](https://unsplash.com/photos/a-small-white-dog-being-cut-with-a-pair-of-scissors-LpK2xddrElI),
[floor cleaning by Vitaly Gariev](https://unsplash.com/photos/a-woman-mops-a-bright-modern-living-room-floor-2NcTLdFHpH8),
and [surface cleaning by Anton](https://unsplash.com/photos/person-wiping-surface-with-paper-towel-SnKfmC1I9fU).
The images are associated with the original seeded service descriptions; other
services use a neutral placeholder. The seeded company names have original
illustrated marks; other names use a typographic initial.

## Deploy from GitHub Actions

On pushes to `main`, the workflow runs backend tests and builds both apps. When those jobs pass, it publishes these images to ECR and deploys that commit to EC2 automatically:

- `booking-concierge-api`
- `booking-concierge-web`

The workflow targets `us-east-2` directly; create both ECR repositories in that region. No AWS region Actions variable is needed.

Set these repository Actions secrets:

- `AWS_ROLE_TO_ASSUME`: ARN of the AWS IAM role that GitHub assumes through OIDC. Its trust policy must allow `repo:etechnologiesng/BookingConciege:ref:refs/heads/main`. Grant it ECR push permissions: `ecr:GetAuthorizationToken` on `*`, and `ecr:BatchCheckLayerAvailability`, `ecr:CompleteLayerUpload`, `ecr:InitiateLayerUpload`, `ecr:PutImage`, and `ecr:UploadLayerPart` on both image repositories.
- `EC2_HOST`: public DNS name or IP of the EC2 host.
- `EC2_USERNAME`: SSH login for that instance (for example, `ubuntu` or `ec2-user`).
- `EC2_SSH_PRIVATE_KEY`: private key for that SSH user, including its PEM begin/end lines.
- `EC2_HOST_FINGERPRINT`: verified SSH host fingerprint in `SHA256:...` format. Obtain it from the instance's host key and verify it through a trusted channel before saving it.

Create ECR repositories named `booking-concierge-api` and `booking-concierge-web`. Attach an EC2 instance profile with ECR pull permissions (`ecr:GetAuthorizationToken` on `*`; `ecr:BatchGetImage` and `ecr:GetDownloadUrlForLayer` on both repositories). Install Docker Engine, the Compose plugin, and AWS CLI on EC2. Allow inbound SSH from the GitHub runner or use a self-hosted runner with a fixed IP allowed by the instance security group. The workflow copies `compose.yaml` and `Caddyfile` into `~/booking-concierge`, then runs `docker compose pull` and `docker compose up -d` with the just-published commit SHA.

Before the first deployment, create `~/booking-concierge/.env` on EC2 from `.env.example` and set `DOMAIN_NAME` to the public hostname for this app and `ACME_EMAIL` to an address for certificate notices. Point the hostname's DNS A record to the EC2 public IP before starting the stack. Open inbound TCP ports 80 and 443 in the EC2 security group; UDP 443 is optional for HTTP/3. Caddy automatically obtains and renews the HTTPS certificate and redirects HTTP to HTTPS when the public DNS and ports are reachable. Keep the EC2 public IP stable (for example, with an Elastic IP) so DNS continues to point to the instance.

After accepting Seq's terms, Compose sets `ACCEPT_EULA: "Y"` directly for both Seq instances and binds the operational Seq UI to `127.0.0.1:5341`; neither setting needs an environment variable or GitHub secret. Configure a strong `SEQ_ADMIN_PASSWORD`, a different strong `SEQ_PUBLIC_ADMIN_PASSWORD`, and `OPENAI_API_KEY` for AI chat. Without the key, visitors can browse the site but cannot send chat messages. This file stays on EC2 and is not a GitHub secret. The operational Seq instance remains bound to localhost. The separate `seq-public` instance is isolated on its own volume and is reachable at `https://seq.<DOMAIN_NAME>`; it does not receive application logs.

For a public Seq dashboard, add a DNS A record for `seq.<DOMAIN_NAME>` to the EC2 public IP. After deployment, sign in to that isolated instance, create only synthetic demo events, and build a dashboard from those events. Create a read-only API key there and use Seq's dashboard share URL with that key. Seq warns that anyone who obtains the URL/key can query the underlying instance data, so keep only curated synthetic data in this instance. Do not copy operational logs or real customer data into it. The public Seq instance and dashboard are empty until you add this content.

For a public Langfuse report, open one sanitized demo trace in the Langfuse project, use the trace's More actions menu, and choose **Make Public**. This creates a link that anyone can view; the entire selected trace is shared. Keep `LANGFUSE_CAPTURE_CONTENT=false` unless you intentionally want input/output text recorded. Public trace sharing depends on the Langfuse plan and organization setting; if the option is unavailable, the project owner must enable it or use a supported plan. The application publishes traces and evaluation scores, but does not automatically make traces public. The `.env` file is required because Compose needs the app hostname, certificate email, and Seq password on every invocation, including deploys.

To send traces and evaluation scores to Langfuse, set these values in the EC2 `.env`:

- `LANGFUSE_BASE_URL`: `https://cloud.langfuse.com` for Langfuse Cloud, or your self-hosted Langfuse URL.
- `LANGFUSE_PROJECT_ID`: the project ID from Langfuse.
- `LANGFUSE_SECRET_KEY`: the project's secret ingestion key. Keep it on EC2; it is not needed by the GitHub workflow.
- `LANGFUSE_CAPTURE_CONTENT`: leave `false` to avoid recording chat input/output text. Set `true` only if you want those contents captured in traces.

The API skips Langfuse export when project ID or secret key is empty. It exports traces over OTLP/HTTP and posts evaluation scores to Langfuse.

## Run on EC2

For manual deployment, set `ECR_REGISTRY`, `AWS_REGION`, and `IMAGE_TAG` in `.env` as well. Set `OPENAI_API_KEY` there if the concierge should answer with the AI agent.

From the repository directory on EC2, authenticate Docker and start the stack:

```sh
set -a
. ./.env
set +a
aws ecr get-login-password --region "$AWS_REGION" \
  | docker login --username AWS --password-stdin "$ECR_REGISTRY"
docker compose pull
docker compose up -d
```

The Caddy container listens publicly on ports 80 and 443 and reverse proxies HTTPS traffic to the web container. The web container proxies `/api` requests to the API container over the Compose network. The API and web containers are not published directly on host ports. SQLite, Seq, and Caddy certificate data persist in Docker volumes. Seq's UI binds to localhost on port 5341 by default; use an SSH tunnel or a private reverse proxy to access it remotely, and keep it off the public internet.

After deployment, check `curl -fsS "https://$DOMAIN_NAME/api/health"`. The
response should report `"aiConfigured":true` when the key is present. This
checks only that a key is configured, not that it is valid or has available
quota; send a test message and verify an estimate and booking confirmation before
relying on the demo.

Before deploying Seq, review its [Docker deployment terms and configuration](https://datalust.co/docs/docker-deployment-overview) and accept the Seq EULA. Compose sets the acceptance value directly. Replace `SEQ_ADMIN_PASSWORD` and `SEQ_PUBLIC_ADMIN_PASSWORD` before the first start. The first-run password setting is only applied when Seq initializes an empty data volume.

After an automatic deploy, the instance is running the commit SHA from that push. For manual updates, run the Compose commands after publishing a new image and update `IMAGE_TAG` to that commit SHA.
