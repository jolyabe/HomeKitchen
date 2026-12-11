#!/usr/bin/env bash
set -euo pipefail

if [[ ! ${SSH_ORIGINAL_COMMAND:-} =~ ^deploy\ ([0-9a-f]{40})$ ]]; then
    printf 'Expected deploy followed by a full Git commit SHA.\n' >&2
    exit 2
fi

revision=${BASH_REMATCH[1]}
incoming_image="home-kitchen-api:$revision"
live_tag=home-kitchen-kitchen-api:latest

exec 9>/run/lock/home-kitchen-deploy.lock
flock --exclusive --timeout 120 9
cd /opt/course-apps/kitchen

container=$(docker compose ps --quiet kitchen-api)
previous_image=
if [[ -n $container ]]; then
    previous_image=$(docker inspect --format '{{.Image}}' "$container")
fi

gzip -dc | docker image load --quiet
docker image inspect "$incoming_image" > /dev/null
docker image tag "$incoming_image" "$live_tag"

if docker compose up --detach --no-build --pull never kitchen-api &&
    curl --fail --silent --show-error --retry 8 --retry-all-errors --max-time 5 \
        http://127.0.0.1:5278/health &&
    curl --fail --silent --show-error --max-time 10 \
        --output /dev/null http://127.0.0.1:5278/api/recipes; then
    printf '\nDeployed Home Kitchen %s\n' "$revision"
    exit 0
fi

printf '\nHealth check failed for Home Kitchen %s.\n' "$revision" >&2
docker compose logs --no-color --tail 30 kitchen-api >&2 || true
if [[ -n $previous_image ]]; then
    docker image tag "$previous_image" "$live_tag"
    docker compose up --detach --no-build --pull never kitchen-api
fi
exit 1
