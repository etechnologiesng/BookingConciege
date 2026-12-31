# EC2 deployment

## Publish images from GitHub Actions

The `main` branch workflow runs backend tests and builds both apps. After those jobs pass, it publishes these images to ECR:

- `booking-concierge-api`
- `booking-concierge-web`

Configure the repository with Actions variables named `AWS_REGION` and `ENABLE_ECR_PUBLISH=true`, plus an Actions secret named `AWS_ROLE_TO_ASSUME`. Configure the role's GitHub OIDC trust for `repo:etechnologiesng/BookingConciege:ref:refs/heads/main`. Its ECR permissions need `ecr:GetAuthorizationToken` plus `ecr:BatchCheckLayerAvailability`, `ecr:CompleteLayerUpload`, `ecr:InitiateLayerUpload`, `ecr:PutImage`, and `ecr:UploadLayerPart` for both image repositories. Create the two ECR repositories before enabling `ENABLE_ECR_PUBLISH`.

## Run on EC2

Give the EC2 instance profile permission to authenticate to ECR and pull images. Install Docker Engine, the Compose plugin, and the AWS CLI on the instance. Copy `.env.example` to `.env`, then set `ECR_REGISTRY` to the account's ECR registry, `AWS_REGION` to the ECR region, and `IMAGE_TAG` to a commit SHA published by Actions (or `latest`). Set `OPENAI_API_KEY` if the concierge should answer with the AI agent.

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

The web container listens on port 3000 and proxies `/api` requests to the API container over the Compose network. The API is not published on a host port. SQLite data and Seq data persist in the `booking-data` and `seq-data` Docker volumes. Seq's UI binds to localhost on port 5341 by default; use an SSH tunnel or a private reverse proxy to access it remotely, and keep it off the public internet.

Before starting Seq, review its [Docker deployment terms and configuration](https://datalust.co/docs/docker-deployment-overview). Set `SEQ_ACCEPT_EULA=Y` in `.env` only after accepting the Seq EULA, and replace `SEQ_ADMIN_PASSWORD` before the first start. The first-run password setting is only applied when Seq initializes an empty data volume.

The workflow publishes images; it does not connect to EC2 or restart containers. Run the Compose commands after publishing a new image, updating `IMAGE_TAG` to that commit SHA.
