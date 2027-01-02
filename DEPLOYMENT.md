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

On pushes to `main`, GitHub Actions runs backend tests, frontend checks, and the agent regression evaluation. The evaluation also runs on pull requests from this repository; forked pull requests skip the secret-backed evaluation. If checks pass on `main`, it copies the application source, `compose.yaml`, and `Caddyfile` to EC2 over SSH. Docker builds the API and web images on EC2, then Compose restarts the services. This deployment does not use ECR, AWS credentials, or an AWS OIDC role.

The checked-in `EvaluationCases.json` is the source for the `booking-concierge-regression` Langfuse dataset. Each evaluation run syncs its stable case IDs to the dataset, emits an OpenTelemetry experiment, and submits the local and relevance scores to Langfuse. Set `OPENAI_API_KEY` for the agent evaluator. Langfuse publishing uses the same `LANGFUSE_BASE_URL`, `LANGFUSE_PROJECT_ID` (or `LANGFUSE_PUBLIC_KEY`), and `LANGFUSE_SECRET_KEY` values documented below. Keep evaluation examples synthetic; do not put real customer details in the dataset.

Set these repository Actions secrets:

- `EC2_HOST`: public DNS name or IP of the EC2 host.
- `EC2_USERNAME`: SSH login for that instance (for example, `ubuntu` or `ec2-user`).
- `EC2_SSH_PRIVATE_KEY`: private key for that SSH user, including its PEM begin/end lines.

Install Docker Engine and the Compose plugin on EC2. The workflow installs Buildx v0.38.1 for the SSH user before building because Compose requires Buildx 0.17 or newer. Allow inbound SSH from the GitHub runner or use a self-hosted runner with a fixed IP allowed by the instance security group. Allow inbound TCP ports 80 and 443 for Caddy. The instance also needs outbound internet access to download Docker base images and NuGet/npm packages during builds.

The workflow passes these GitHub Actions secrets directly to the remote Compose process; it does not write them to disk on EC2. Keep the secret values in GitHub Actions Secrets. For manual deployment, use a private `.env` on EC2 and do not commit it.

Caddy automatically obtains and renews HTTPS certificates once DNS points `bookingconciege.eeny.tech` and `seq.bookingconciege.eeny.tech` to the EC2 public IP and ports 80/443 are reachable. Keep the public IP stable, for example with an Elastic IP.

For a public Seq dashboard, sign in to the isolated `seq-public` instance at `https://seq.<DOMAIN_NAME>`, add only synthetic demo events, and build a dashboard from those events. Create a read-only API key there and use Seq�s dashboard share URL with that key. Anyone with the URL/key can query the underlying instance data, so keep only curated synthetic data in this instance. It does not receive application logs and remains empty until demo content is added.

For a public Langfuse report, open one sanitized demo trace in the Langfuse project, use the trace�s More actions menu, and choose **Make Public**. This shares the entire selected trace. Keep `LANGFUSE_CAPTURE_CONTENT=false` unless you intentionally want input/output text recorded. Public trace sharing depends on the Langfuse plan and organization settings. The application publishes traces and evaluation scores but does not automatically make traces public.

To send traces and evaluation scores to the US Langfuse project, set these values as GitHub Actions secrets:

- `LANGFUSE_BASE_URL=https://us.cloud.langfuse.com`
- `LANGFUSE_PROJECT_ID`: the value labelled `LANGFUSE_PUBLIC_KEY` in Langfuse.
- `LANGFUSE_SECRET_KEY`: the project secret key. Keep it private on EC2.
- `LANGFUSE_CAPTURE_CONTENT=false` to omit chat input/output text from traces.

The API skips Langfuse export when project ID or secret key is empty. It exports traces over OTLP/HTTP and posts evaluation scores to Langfuse.

## Run on EC2

For a manual deployment, copy the repository source, `compose.yaml`, and `Caddyfile` into the deployment directory. Keep the existing `.env` there. From that directory, run:

```sh
docker compose build --pull
docker compose up -d --remove-orphans
```

The Caddy container listens publicly on ports 80 and 443 and reverse proxies HTTPS traffic to the web container. The web container proxies `/api` requests to the API container over the Compose network. SQLite, Seq, and Caddy certificate data persist in Docker volumes. The operational Seq UI binds to localhost on port 5341; use an SSH tunnel to access it remotely.

After deployment, check `curl -fsS "https://$DOMAIN_NAME/api/health"`. The response should report `"aiConfigured":true` when the key is present. This checks only that a key is configured, not that it is valid or has available quota; send a test message and verify an estimate and booking confirmation before relying on the demo.

Before deploying Seq, review its [Docker deployment terms and configuration](https://datalust.co/docs/docker-deployment-overview) and accept the Seq EULA. Compose sets the acceptance value directly. The first-run password settings are applied only when Seq initializes an empty data volume.