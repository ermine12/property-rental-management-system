# Property and rental API handoff

The API uses the shared .NET 8 project and SQL Server migration. Development startup migrates and seeds the configured database. Use a dedicated local database for these tests.

## Run locally

On the configured development machine, restart the database if stopped and start the API from the repository root.

```bash
docker start dwelio-dev
source ~/.config/dwelio/member2.env
ASPNETCORE_ENVIRONMENT=Development dotnet run --project Backend --no-launch-profile --urls http://127.0.0.1:5188
```

On another machine, supply your own development SQL Server connection in `ConnectionStrings__DefaultConnection` and a random signing key of at least 32 bytes in `JwtSettings__SecretKey`. Keep both outside Git.

Open [Swagger](http://127.0.0.1:5188/swagger). Run `python3 tests/rental_api.py` in another terminal to exercise all 47 API operations, including a rental from registration through lease end. Each run adds test records to the configured database. Set `DWELIO_TEST_BASE` if the API is listening on a different local address.

## Client examples

All routes use `/api/v1`. Use the seeded accounts in the integration guide. Paste the returned access token into Swagger's bearer authorization dialog. These requests show the workflow using curl. Replace the ID variables with values from the preceding responses.

```bash
api=http://127.0.0.1:5188/api/v1
curl "$api/vacant-units?location=Addis&minRent=1000&page=1&pageSize=20"
curl "$api/unit-types"
curl "$api/properties" -H "Authorization: Bearer $OWNER_TOKEN" \
  --json '{"propertyName":"Lake House","city":"Addis Ababa","subCity":"Bole","address":"Main Road"}'
curl "$api/properties/$PROPERTY_ID/units" -H "Authorization: Bearer $OWNER_TOKEN" \
  --json "{\"unitNumber\":\"101\",\"unitTypeId\":$TYPE_ID,\"bedrooms\":1,\"monthlyRent\":7000}"
curl "$api/applications" -H "Authorization: Bearer $TENANT_TOKEN" \
  --json "{\"unitId\":$UNIT_ID,\"desiredMoveInDate\":\"$(date -d tomorrow +%F)\",\"note\":\"Available next week\"}"
curl -X POST "$api/applications/$APPLICATION_ID/approve" -H "Authorization: Bearer $OWNER_TOKEN"
```

Property status accepts `{"isActive":false}`. Unit status accepts `{"status":"Under Maintenance"}` or `{"status":"Vacant"}`. Inactive properties are excluded from search, submission and approval. Move-in dates use the Ethiopian local calendar day (UTC+3, Gregorian). Search matches city or sub-city and includes both rent bounds.

## Lease integration

Approval leaves the unit Vacant. Member 3 should recheck availability, property activity, ownership and the Approved application before creating the lease. Use the application's unit and tenant IDs. Only lease creation marks the unit Occupied, marks the application Leased and rejects competing pending applications.
