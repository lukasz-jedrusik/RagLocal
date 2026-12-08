#!/bin/sh
# Idempotently configures the master realm: removes the legacy rag-local client,
# creates or updates rag-local-ui and rag-local-api, and ensures the john.doe user exists.
set -eu

KC=/opt/keycloak/bin/kcadm.sh
SERVER=http://keycloak:8080
REALM=master
CONFIG_DIR=/config

echo "Waiting for Keycloak at $SERVER..."
until $KC config credentials --server "$SERVER" --realm master \
  --user "$KC_BOOTSTRAP_ADMIN_USERNAME" --password "$KC_BOOTSTRAP_ADMIN_PASSWORD" >/dev/null 2>&1; do
  sleep 3
done

client_id_of() {
  $KC get clients -r "$REALM" -q clientId="$1" --fields id --format csv --noquotes | tr -d '\r' | head -n 1
}

legacy_id=$(client_id_of rag-local)
if [ -n "$legacy_id" ]; then
  echo "Deleting legacy client rag-local"
  $KC delete "clients/$legacy_id" -r "$REALM"
fi

for name in rag-local-ui rag-local-api; do
  id=$(client_id_of "$name")
  if [ -n "$id" ]; then
    echo "Updating client $name"
    $KC update "clients/$id" -r "$REALM" -f "$CONFIG_DIR/$name.json"
  else
    echo "Creating client $name"
    $KC create clients -r "$REALM" -f "$CONFIG_DIR/$name.json"
  fi
done

user_id=$($KC get users -r "$REALM" -q username=john.doe --fields id --format csv --noquotes | tr -d '\r' | head -n 1)
if [ -z "$user_id" ]; then
  echo "Creating user john.doe"
  $KC create users -r "$REALM" -s username=john.doe -s enabled=true \
    -s firstName=John -s lastName=Doe -s email=john.doe@example.com -s emailVerified=true
fi
$KC set-password -r "$REALM" --username john.doe --new-password 'Pass.123!'

echo "Keycloak configuration done"
