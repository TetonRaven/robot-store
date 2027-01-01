#!/bin/bash
set -eu

usage() {
    echo "Usage: ${0##*/} [dev|prod] [mono|order]" >&2
    exit 2
}

(( $# <= 2 )) || usage
environment=${1-dev}
service=${2-mono}
if [[ $# == 1 && ( $1 == order || $1 == mono ) ]]; then
    environment=dev
    service=$1
fi

case "$environment/$service" in
    dev/mono)   id=e197054c-3f61-4c53-937c-ec72b5110439 ;;
    dev/order)  id=9aa61464-e566-486c-b62a-e4e1427b47ad ;;
    prod/mono)  id=bdf6e007-8a0d-4bf3-9d98-5a5042a336c7 ;;
    prod/order) id=71bf8dde-3263-41c7-ba1d-b1bb7cc5b0a8 ;;
    *) usage ;;
esac

if ! az account show -o none 2>/dev/null; then
    az login -o none
fi

token=$(az account get-access-token \
    --scope "api://$id/access_as_user" \
    --query accessToken -o tsv)

if [[ -z $token ]]; then
    echo "Azure returned an empty token." >&2
    exit 1
fi

printf '%s' "$token" | pbcopy
echo "Copied $environment $service token to clipboard."
