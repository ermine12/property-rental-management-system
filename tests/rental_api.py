"""Run against a disposable, development-seeded local SQL Server database."""
import json
from concurrent.futures import ThreadPoolExecutor
from datetime import date, datetime, timedelta, timezone
from os import environ
from re import compile, escape
from threading import Lock
from urllib.error import HTTPError
from urllib.request import Request, urlopen
from uuid import uuid4

base = environ.get('DWELIO_TEST_BASE', 'http://127.0.0.1:5188')
tag = uuid4().hex[:10]
tokens = {}
exercised = set()
coverage_lock = Lock()

# Published method and path pairs from the API design, without the /api/v1 prefix.
expected_operations = {
    tuple(line.split()) for line in """
POST /auth/register
POST /auth/login
POST /auth/logout
GET /me
PUT /me/password
GET /users
PATCH /users/{id}/status
GET /unit-types
POST /unit-types
PUT /unit-types/{id}
DELETE /unit-types/{id}
GET /properties
POST /properties
GET /properties/{id}
PUT /properties/{id}
PATCH /properties/{id}/status
GET /properties/{propertyId}/units
POST /properties/{propertyId}/units
GET /units/{id}
PUT /units/{id}
PATCH /units/{id}/status
DELETE /units/{id}
GET /vacant-units
GET /vacant-units/{id}
POST /applications
GET /applications
GET /applications/{id}
POST /applications/{id}/approve
POST /applications/{id}/reject
POST /applications/{id}/cancel
POST /leases
GET /leases
GET /leases/{id}
POST /leases/{id}/end
POST /invoices/generate
GET /invoices
GET /invoices/{id}
POST /invoices/{invoiceId}/payments
GET /invoices/{invoiceId}/payments
POST /maintenance-requests
GET /maintenance-requests
GET /maintenance-requests/{id}
PATCH /maintenance-requests/{id}/status
GET /reports/occupancy
GET /reports/rent-collection
GET /reports/outstanding-balances
GET /reports/system-summary
""".strip().splitlines()
}


def call(method, path, actor=None, body=None, expected=200):
    headers = {'Content-Type': 'application/json'}
    if actor:
        headers['Authorization'] = 'Bearer ' + tokens[actor]
    request = Request(base + '/api/v1/' + path,
                      json.dumps(body).encode() if body is not None else None,
                      headers, method=method)
    try:
        response = urlopen(request, timeout=30)
    except HTTPError as error:
        response = error
    data = response.read()
    if 200 <= response.status < 300:
        actual_path = '/' + path.partition('?')[0]
        operation = next(key for key, pattern in route_patterns.items()
                         if key[0] == method and pattern.fullmatch(actual_path))
        with coverage_lock:
            exercised.add(operation)
    if expected is None:
        return response.status
    assert response.status == expected, (method, path, response.status, data[:500])
    if expected == 201:
        assert response.headers['Location']
    return json.loads(data) if data else None


def login(actor, email, password):
    tokens[actor] = call('POST', 'auth/login', body=dict(email=email, password=password))['accessToken']


with urlopen(base + '/swagger/v1/swagger.json', timeout=30) as swagger:
    paths = json.load(swagger)['paths']
published = {(method.upper(), path.removeprefix('/api/v1')) for path, operations in paths.items()
             for method in operations if method.upper() in {'GET', 'POST', 'PUT', 'PATCH', 'DELETE'}}
assert published == expected_operations, (sorted(expected_operations - published), sorted(published - expected_operations))

# OpenAPI templates contain named IDs, while the requests use actual database IDs.
route_patterns = {operation: compile('/'.join('[0-9]+' if part.startswith('{') else escape(part)
                                               for part in operation[1].split('/')))
                  for operation in expected_operations}

for name in ('owner1', 'owner2', 'tenant1', 'tenant2', 'admin'):
    login(name, name + '@dwelio.com', name.rstrip('12').title() + '@1234')

owner, tenant = 'owner1', 'tenant1'
email = tag + '@example.com'
account = call('POST', 'auth/register', None, dict(fullName='API Test', email=email,
               password='Rental@1234', phoneNumber='0912345678', role='Tenant'), 201)
login('test', email, 'Rental@1234')
call('GET', 'me', 'test')
call('PUT', 'me/password', 'test', dict(currentPassword='Rental@1234',
     newPassword='Updated@1234', confirmPassword='Updated@1234'), 204)
call('POST', 'auth/logout', 'test', expected=204)
call('GET', 'users', 'admin')
call('PATCH', f"users/{account['userId']}/status", 'admin', dict(isActive=False))
call('GET', 'reports/system-summary', 'admin')
kind = call('POST', 'unit-types', 'admin', dict(typeName=tag), 201)
kind_path = f"unit-types/{kind['unitTypeId']}"
call('PUT', kind_path, 'admin', dict(typeName=tag + 'updated'))
call('DELETE', kind_path, 'admin', expected=204)
type_id = call('GET', 'unit-types')[0]['unitTypeId']
print('Task 1 passed')

call('GET', 'properties', expected=401)
call('GET', 'properties', tenant, expected=403)
for prop in call('GET', 'properties', owner)['items']:
    parent = f"properties/{prop['propertyId']}"
    occupied = [u for u in call('GET', parent + '/units', owner)['items'] if u['status'] == 'Occupied']
    if occupied:
        call('PATCH', parent + '/status', owner, dict(isActive=False), 409)
        occupied_path = f"units/{occupied[0]['unitId']}"
        call('DELETE', occupied_path, owner, expected=409)
        call('PATCH', occupied_path + '/status', owner, dict(status='Vacant'), 409)
        break
else:
    raise AssertionError('Expected seeded occupied unit')

details = dict(propertyName=tag, city='Addis Ababa', subCity=tag, address='Test street')
prop = call('POST', 'properties', owner, details, 201)
parent = f"properties/{prop['propertyId']}"
call('GET', parent, 'owner2', expected=403)
call('GET', parent, owner)
call('PUT', parent, owner, dict(details, address='Second street'))
units = parent + '/units'
unit = dict(unitNumber='101', unitTypeId=type_id, bedrooms=0, monthlyRent=5000)
call('POST', units, owner, dict(unit, monthlyRent=0), 400)
uid = call('POST', units, owner, unit, 201)['unitId']
call('POST', units, owner, unit, 409)
path = f'units/{uid}'
call('GET', path, owner)
call('PUT', path, owner, dict(unit, bedrooms=1))
call('PATCH', path + '/status', owner, dict(status='Occupied'), 400)
search = f'vacant-units?location={tag}&unitTypeId={type_id}&minRent=5000&maxRent=5000'
assert call('GET', search)['totalCount'] == 1
call('GET', f'vacant-units/{uid}')
for active in (False, True):
    call('PATCH', parent + '/status', owner, dict(isActive=active), 204)
    assert call('GET', search)['totalCount'] == int(active)
extra = call('POST', units, owner, dict(unit, unitNumber='102'), 201)
call('DELETE', f"units/{extra['unitId']}", owner, expected=204)
print('Properties, units and search passed')

payload = dict(unitId=uid, desiredMoveInDate=str(date.today() + timedelta(days=10)), note='Test')
call('POST', 'applications', tenant, dict(payload, desiredMoveInDate='2000-01-01'), 400)


def apply():
    result = call('POST', 'applications', tenant, payload, 201)
    return f"applications/{result['applicationId']}"


app = apply()
call('POST', 'applications', tenant, payload, 409)
call('GET', app, 'tenant2', expected=403)
call('POST', app + '/approve', 'owner2', expected=403)
call('POST', app + '/reject', owner, dict(reason=' '), 400)
call('PATCH', path + '/status', owner, dict(status='Under Maintenance'), 204)
assert not call('GET', search)['items']
call('POST', app + '/approve', owner, expected=409)
call('PATCH', path + '/status', owner, dict(status='Vacant'), 204)
call('POST', app + '/reject', owner, dict(reason='Unavailable'))
assert call('GET', app, tenant)['rejectionReason'] == 'Unavailable'
assert call('POST', apply() + '/cancel', tenant)['status'] == 'Cancelled'
call('DELETE', path, owner, expected=409)
app = apply()
with ThreadPoolExecutor(2) as pool:
    cancel = pool.submit(call, 'POST', app + '/cancel', tenant, None, None)
    reject = pool.submit(call, 'POST', app + '/reject', owner, dict(reason='Test'), None)
    assert sorted([cancel.result(), reject.result()]) == [200, 409]
with ThreadPoolExecutor(2) as pool:
    submissions = [pool.submit(call, 'POST', 'applications', tenant, payload, None) for _ in range(2)]
    assert sorted(f.result() for f in submissions) == [201, 409]
pending = call('GET', f'applications?status=Pending&unitId={uid}', owner)
assert pending['totalCount'] == 1
app = f"applications/{pending['items'][0]['applicationId']}"
assert call('POST', app + '/approve', owner)['status'] == 'Approved'
assert call('GET', path, owner)['status'] == 'Vacant'
print('Applications passed. Ready for lease creation:', app, path)

start = date(2020, 2, 10)
lease_terms = dict(applicationId=int(app.split('/')[-1]), startDate=start.isoformat(),
                   endDate=date(2090, 3, 20).isoformat(), monthlyRent=5400,
                   securityDeposit=1000, rentDueDay=5)
competing = call('POST', 'applications', 'tenant2', payload, 201)
competing_path = f"applications/{competing['applicationId']}"

call('GET', 'leases', expected=401)
call('GET', 'leases', 'admin', expected=403)
call('POST', 'leases', tenant, lease_terms, 403)
call('POST', 'leases', 'owner2', lease_terms, 403)
call('POST', 'leases', owner, dict(lease_terms, endDate=start.isoformat()), 400)
call('POST', 'leases', owner, dict(lease_terms, rentDueDay=29), 400)
call('POST', 'leases', owner, {key: value for key, value in lease_terms.items() if key != 'startDate'}, 400)
call('POST', 'leases', owner, dict(lease_terms, applicationId=competing['applicationId']), 409)

call('PATCH', path + '/status', owner, dict(status='Under Maintenance'), 204)
call('POST', 'leases', owner, lease_terms, 409)
assert call('GET', app, tenant)['status'] == 'Approved'
call('PATCH', path + '/status', owner, dict(status='Vacant'), 204)
call('PATCH', parent + '/status', owner, dict(isActive=False), 204)
call('POST', 'leases', owner, lease_terms, 409)
call('PATCH', parent + '/status', owner, dict(isActive=True), 204)

with ThreadPoolExecutor(2) as pool:
    creations = [pool.submit(call, 'POST', 'leases', owner, lease_terms, None) for _ in range(2)]
    assert sorted(f.result() for f in creations) == [201, 409]

active_leases = call('GET', 'leases?status=Active', owner)['items']
created = [lease for lease in active_leases if lease['applicationId'] == lease_terms['applicationId']]
assert len(created) == 1
lease = created[0]
lease_path = f"leases/{lease['leaseId']}"
assert lease['unitId'] == uid and lease['tenantId'] == call('GET', app, tenant)['tenantId']
assert lease['monthlyRent'] == 5400 and lease['status'] == 'Active'
assert lease['actualEndDate'] is None and lease['ownerName'] and lease['ownerPhoneNumber']
assert call('GET', lease_path, tenant) == lease
assert any(row['leaseId'] == lease['leaseId'] for row in call('GET', 'leases?status=Active', tenant)['items'])
for outsider in ('tenant2', 'owner2'):
    call('GET', lease_path, outsider, expected=403)
    assert all(row['leaseId'] != lease['leaseId'] for row in call('GET', 'leases', outsider)['items'])
assert call('GET', path, owner)['status'] == 'Occupied'
assert call('GET', app, tenant)['status'] == 'Leased'
rejected = call('GET', competing_path, 'tenant2')
assert rejected['status'] == 'Rejected' and rejected['rejectionReason']
assert call('GET', search)['totalCount'] == 0
call('PATCH', parent + '/status', owner, dict(isActive=False), 409)
call('PATCH', path + '/status', owner, dict(status='Vacant'), 409)

baseline = call('GET', 'invoices', tenant)['totalOutstanding']
generation = dict(year=2090, month=2)
call('POST', 'invoices/generate', tenant, generation, 403)
call('POST', 'invoices/generate', owner, dict(year=2090, month=13), 400)
assert call('POST', 'invoices/generate', 'owner2', generation) == dict(created=0, skipped=0)
assert call('POST', 'invoices/generate', owner, dict(year=2090, month=4)) == dict(created=0, skipped=0)
with ThreadPoolExecutor(2) as pool:
    jobs = [pool.submit(call, 'POST', 'invoices/generate', owner, generation) for _ in range(2)]
    assert sorted((f.result()['created'], f.result()['skipped']) for f in jobs) == [(0, 1), (1, 0)]

assert call('POST', 'invoices/generate', owner, generation) == dict(created=0, skipped=1)
assert call('POST', 'invoices/generate', owner, dict(year=2020, month=2)) == dict(created=1, skipped=0)
invoice_filter = f"invoices?leaseId={lease['leaseId']}"
bill_page = call('GET', invoice_filter + '&year=2090&month=2&status=Unpaid&pageSize=1', tenant)
assert bill_page['totalCount'] == 1 and bill_page['totalOutstanding'] == baseline + 10800
bill = bill_page['items'][0]
assert bill['amountDue'] == 5400 and bill['dueDate'] == '2090-02-05'
assert bill['amountPaid'] == 0 and bill['balance'] == 5400
bill_path = f"invoices/{bill['invoiceId']}"
payment_path = bill_path + '/payments'
assert call('GET', bill_path, tenant)['payments'] == []
assert 'totalOutstanding' not in call('GET', invoice_filter, owner)
call('GET', bill_path, expected=401)
call('GET', bill_path, 'admin', expected=403)
call('GET', 'invoices/2147483647', owner, expected=404)
call('GET', invoice_filter + '&status=Settled', owner, expected=400)
assert call('GET', invoice_filter, 'tenant2')['items'] == []
for outsider in ('tenant2', 'owner2'):
    call('GET', bill_path, outsider, expected=403)
    call('GET', payment_path, outsider, expected=403)

payment = dict(paymentDate=date.today().isoformat(), amount=1000, paymentMethod='Cash')
call('POST', payment_path, tenant, payment, 403)
call('POST', payment_path, 'owner2', payment, 403)
call('POST', payment_path, owner, dict(payment, amount=0), 400)
call('POST', payment_path, owner, dict(payment, amount=1.001), 400)
call('POST', payment_path, owner, dict(payment, paymentMethod='Card'), 400)
call('POST', payment_path, owner, {key: value for key, value in payment.items() if key != 'paymentDate'}, 400)
assert call('POST', payment_path, owner, payment, 201)['amount'] == 1000
partial = call('GET', invoice_filter + '&status=Partially%20Paid', owner)['items']
assert len(partial) == 1 and partial[0]['amountPaid'] == 1000 and partial[0]['balance'] == 4400

large_payment = dict(payment, amount=3000, paymentMethod='Bank Transfer', referenceNumber='bank-slip')
with ThreadPoolExecutor(2) as pool:
    jobs = [pool.submit(call, 'POST', payment_path, owner, large_payment, None) for _ in range(2)]
    assert sorted(f.result() for f in jobs) == [201, 409]
payment_conflict = call('POST', payment_path, owner, large_payment, 409)
assert '1400.00 ETB' in payment_conflict['detail']
partial = call('GET', bill_path, tenant)
assert partial['status'] == 'Partially Paid' and partial['amountPaid'] == 4000 and partial['balance'] == 1400
assert any(p['referenceNumber'] == 'bank-slip' for p in partial['payments'])
assert call('GET', payment_path + '?pageSize=1', tenant)['totalCount'] == 2
call('POST', payment_path, owner, dict(payment, amount=1400, paymentMethod='Mobile Money'), 201)
settled = call('GET', bill_path, tenant)
assert settled['status'] == 'Paid' and settled['balance'] == 0 and len(settled['payments']) == 3
call('POST', payment_path, owner, payment, 409)
overdue = call('GET', invoice_filter + '&status=Overdue', tenant)
assert overdue['totalCount'] == 1 and overdue['items'][0]['dueDate'] == '2020-02-05'
assert overdue['totalOutstanding'] == baseline + 5400
assert call('GET', invoice_filter + '&status=Paid', tenant)['totalOutstanding'] == overdue['totalOutstanding']
assert call('GET', invoice_filter + '&status=Unpaid', owner)['items'] == []
overdue_path = f"invoices/{overdue['items'][0]['invoiceId']}"

maintenance = dict(title='  Kitchen tap leaking  ', description='Water drips under the kitchen sink.',
                   priority='High')
requests = 'maintenance-requests'
call('GET', requests, expected=401)
call('GET', requests, 'admin', expected=403)
call('POST', requests, owner, maintenance, 403)
call('POST', requests, tenant, dict(maintenance, title=' '), 400)
call('POST', requests, tenant, dict(maintenance, priority='Urgent'), 400)
call('POST', requests, tenant, dict(maintenance, leaseId=0), 400)
call('POST', requests, tenant, dict(maintenance, leaseId=2147483647), 404)
call('POST', requests, 'tenant2', dict(maintenance, leaseId=lease['leaseId']), 403)

email = f'maintenance-{tag}@example.com'
call('POST', 'auth/register', body=dict(fullName='No lease tenant', email=email,
     password='Rental@1234', phoneNumber='0912345678', role='Tenant'), expected=201)
login('no-lease', email, 'Rental@1234')
call('POST', requests, 'no-lease', maintenance, 409)

assert call('GET', 'leases?status=Active', tenant)['totalCount'] > 1
call('POST', requests, tenant, maintenance, 409)
single_lease = call('GET', 'leases?status=Active', 'tenant2')['items']
assert len(single_lease) == 1
auto = call('POST', requests, 'tenant2', maintenance, 201)
assert auto['leaseId'] == single_lease[0]['leaseId']

reported = call('POST', requests, tenant, dict(maintenance, leaseId=lease['leaseId']), 201)
repair_path = f"{requests}/{reported['requestId']}"
assert reported['title'] == 'Kitchen tap leaking'
assert reported['leaseId'] == lease['leaseId'] and reported['unitId'] == uid
assert reported['tenantName'] == lease['tenantName'] and reported['priority'] == 'High'
assert reported['status'] == 'Open' and reported['resolvedAt'] is None and reported['submittedAt'].endswith('Z')
assert call('GET', repair_path, owner) == reported
assert call('GET', repair_path, tenant) == reported
call('GET', f'{requests}/2147483647', owner, expected=404)
call('GET', requests + '?status=Unknown', owner, expected=400)
for outsider in ('owner2', 'tenant2'):
    call('GET', repair_path, outsider, expected=403)
    assert all(row['requestId'] != reported['requestId'] for row in call('GET', requests, outsider)['items'])
assert call('GET', requests + '?status=Open&pageSize=1', owner)['items'][0]['requestId'] == reported['requestId']

status_path = repair_path + '/status'
call('PATCH', status_path, tenant, dict(status='Resolved'), 403)
call('PATCH', status_path, 'owner2', dict(status='Resolved'), 403)
call('PATCH', status_path, owner, dict(status='Finished'), 400)
call('PATCH', status_path, owner, dict(status='In Progress', ownerNotes='a' * 501), 400)
progress = call('PATCH', status_path, owner, dict(status='In Progress', ownerNotes='Plumber scheduled'))
assert progress['status'] == 'In Progress' and progress['resolvedAt'] is None
assert progress['updatedAt'].endswith('Z')
assert call('GET', repair_path, tenant)['ownerNotes'] == 'Plumber scheduled'
assert any(row['requestId'] == reported['requestId']
           for row in call('GET', requests + '?status=In%20Progress', tenant)['items'])

resolved = call('PATCH', status_path, owner, dict(status='Resolved'))
assert resolved['status'] == 'Resolved' and resolved['resolvedAt'].endswith('Z')
assert resolved['ownerNotes'] == 'Plumber scheduled'
call('PATCH', status_path, owner, dict(status='Open'), 409)
assert call('GET', repair_path, tenant) == resolved
edited = call('PATCH', status_path, owner, dict(status='Resolved', ownerNotes=None))
assert edited['resolvedAt'] == resolved['resolvedAt'] and edited['ownerNotes'] is None

for suffix, rent in [('102', 5600), ('103', 6000)]:
    added_unit = call('POST', units, owner, dict(unit, unitNumber=suffix, monthlyRent=rent), 201)
    if suffix == '103':
        call('PATCH', f"units/{added_unit['unitId']}/status", owner, dict(status='Under Maintenance'), 204)
occupied = next(row for row in call('GET', 'reports/occupancy', owner)['items']
                if row['propertyId'] == prop['propertyId'])
assert occupied['totalUnits'] == 3 and occupied['occupiedUnits'] == 1
assert occupied['vacantUnits'] == 1 and occupied['occupancyRate'] == 33.33

end = dict(actualEndDate=(start + timedelta(days=30)).isoformat())
call('POST', lease_path + '/end', tenant, end, 403)
call('POST', lease_path + '/end', 'owner2', end, 403)
call('POST', lease_path + '/end', owner, {}, 400)
call('POST', lease_path + '/end', owner, dict(actualEndDate=(start - timedelta(days=1)).isoformat()), 409)
ended = call('POST', lease_path + '/end', owner, end)
assert ended['status'] == 'Ended' and ended['actualEndDate'] == end['actualEndDate']
assert ended['endDate'] == lease_terms['endDate']
assert call('GET', lease_path, tenant) == ended
assert any(row['leaseId'] == lease['leaseId'] for row in call('GET', 'leases?status=Ended', tenant)['items'])
assert call('GET', path, owner)['status'] == 'Vacant'
assert call('GET', search)['totalCount'] == 1
call('POST', lease_path + '/end', owner, end, 409)
call('POST', 'leases', owner, lease_terms, 409)
call('DELETE', path, owner, expected=409)
print('Leases passed. Created, viewed, and ended:', lease_path)

assert call('POST', 'invoices/generate', owner, dict(year=2090, month=3)) == dict(created=0, skipped=0)
assert call('GET', bill_path, tenant) == settled
call('POST', overdue_path + '/payments', owner, dict(payment, amount=500), 201)
late_payment = call('GET', overdue_path, tenant)
assert late_payment['status'] == 'Overdue' and late_payment['balance'] == 4900
assert call('GET', invoice_filter, tenant)['totalOutstanding'] == baseline + 4900
print('Invoices and payments passed, including simultaneous generation and overpayment checks.')

call('POST', requests, tenant, dict(maintenance, leaseId=lease['leaseId']), 409)
assert call('GET', repair_path, tenant) == edited
assert call('GET', repair_path, owner) == edited
print('Maintenance passed, including lease selection, status, and owner notes.')

occupancy_route = 'reports/occupancy'
collection_route = 'reports/rent-collection?year=2020&month=2'
outstanding_route = 'reports/outstanding-balances'
for route in (occupancy_route, collection_route, outstanding_route):
    call('GET', route, expected=401)
    call('GET', route, tenant, expected=403)
    call('GET', route, 'admin', expected=403)
call('GET', 'reports/system-summary', owner, expected=403)
call('GET', 'reports/system-summary', 'admin')
call('GET', 'reports/rent-collection', owner, expected=400)
call('GET', 'reports/rent-collection?year=2020&month=13', owner, expected=400)

empty_property = call('POST', 'properties', owner, dict(details, propertyName=tag + ' empty'), 201)
occupancy = call('GET', occupancy_route, owner)['items']
empty = next(row for row in occupancy if row['propertyId'] == empty_property['propertyId'])
assert (empty['totalUnits'], empty['occupiedUnits'], empty['vacantUnits'], empty['occupancyRate']) == (0, 0, 0, 0)
vacated = next(row for row in occupancy if row['propertyId'] == prop['propertyId'])
assert (vacated['totalUnits'], vacated['occupiedUnits'], vacated['vacantUnits'], vacated['occupancyRate']) == (3, 0, 2, 0)
assert len(call('GET', occupancy_route + '?pageSize=1', owner)['items']) == 1

call('POST', overdue_path + '/payments', owner, dict(payment, amount=0.17), 201)
collection = call('GET', collection_route, owner)
assert (collection['year'], collection['month']) == (2020, 2)
expected_amounts = dict(invoiced=5400, collected=500.17, outstanding=4899.83)
assert collection['totals'] == expected_amounts
property_collection = next(row for row in collection['properties'] if row['propertyId'] == prop['propertyId'])
assert all(property_collection[key] == value for key, value in expected_amounts.items())
empty_collection = next(row for row in collection['properties'] if row['propertyId'] == empty_property['propertyId'])
assert all(empty_collection[key] == 0 for key in expected_amounts)

paid_month = call('GET', 'reports/rent-collection?year=2090&month=2', owner)
assert paid_month['totals'] == dict(invoiced=5400, collected=5400, outstanding=0)
overdue_report = call('GET', outstanding_route, owner)['items']
reported_bill = next(row for row in overdue_report if row['invoiceId'] == late_payment['invoiceId'])
assert reported_bill['balance'] == 4899.83 and reported_bill['amountPaid'] == 500.17
assert reported_bill['unitNumber'] == lease['unitNumber'] and reported_bill['tenantName'] == lease['tenantName']
assert (reported_bill['billingYear'], reported_bill['billingMonth']) == (2020, 2)
today_utc = datetime.now(timezone.utc).date()
assert reported_bill['daysPastDue'] == (today_utc - date(2020, 2, 5)).days
assert all(row['balance'] > 0 and row['daysPastDue'] > 0 for row in overdue_report)
assert all(row['invoiceId'] != bill['invoiceId'] for row in overdue_report)
assert all(row['propertyId'] != prop['propertyId'] for row in call('GET', occupancy_route, 'owner2')['items'])
assert all(row['propertyId'] != prop['propertyId'] for row in call('GET', outstanding_route, 'owner2')['items'])
other = call('GET', collection_route, 'owner2')
assert all(row['propertyId'] != prop['propertyId'] for row in other['properties'])
assert other['totals'] == dict(invoiced=0, collected=0, outstanding=0)
assert call('GET', invoice_filter + '&status=Overdue', tenant)['items'][0]['balance'] == reported_bill['balance']
print('Owner reports passed, including occupancy, cent-exact totals, overdue days, and ownership.')

# Repeat the handoffs as a fresh owner and tenant with no preexisting rental history.
for actor, role in [('demo-owner', 'Property Owner'), ('demo-tenant', 'Tenant')]:
    email = f'{actor}-{tag}@example.com'
    password = 'Demo-Rental@1234'
    registered = call('POST', 'auth/register', body=dict(fullName=actor, email=email,
                      password=password, phoneNumber='0912345678', role=role), expected=201)
    login(actor, email, password)
    assert call('GET', 'me', actor)['userId'] == registered['userId']

demo_property = call('POST', 'properties', 'demo-owner',
                     dict(details, propertyName='Demo rental ' + tag, subCity='Demo ' + tag), 201)
demo_property_id = demo_property['propertyId']
demo_unit = call('POST', f'properties/{demo_property_id}/units', 'demo-owner',
                 dict(unit, unitNumber='D-1', monthlyRent=3000), 201)
demo_unit_id = demo_unit['unitId']
vacancy_path = f'vacant-units/{demo_unit_id}'
assert call('GET', vacancy_path)['unitId'] == demo_unit_id

move_in = datetime.now(timezone(timedelta(hours=3))).date()
demo_application = call('POST', 'applications', 'demo-tenant',
                        dict(unitId=demo_unit_id, desiredMoveInDate=move_in.isoformat()), 201)
demo_application_path = f"applications/{demo_application['applicationId']}"
assert demo_application['status'] == 'Pending'
assert call('POST', demo_application_path + '/approve', 'demo-owner')['status'] == 'Approved'
assert call('GET', vacancy_path)['unitId'] == demo_unit_id

demo_lease = call('POST', 'leases', 'demo-owner',
                  dict(applicationId=demo_application['applicationId'], startDate=move_in.isoformat(),
                       endDate=(move_in + timedelta(days=90)).isoformat(), monthlyRent=3000,
                       securityDeposit=750, rentDueDay=5), 201)
demo_lease_path = f"leases/{demo_lease['leaseId']}"
assert call('GET', demo_lease_path, 'demo-tenant') == demo_lease
assert call('GET', demo_application_path, 'demo-tenant')['status'] == 'Leased'
call('GET', vacancy_path, expected=404)
assert call('GET', occupancy_route, 'demo-owner')['items'][0]['occupiedUnits'] == 1

period = dict(year=move_in.year, month=move_in.month)
assert call('POST', 'invoices/generate', 'demo-owner', period) == dict(created=1, skipped=0)
demo_invoice = call('GET', 'invoices', 'demo-tenant')['items'][0]
assert demo_invoice['leaseId'] == demo_lease['leaseId'] and demo_invoice['balance'] == 3000
demo_invoice_path = f"invoices/{demo_invoice['invoiceId']}"
call('POST', demo_invoice_path + '/payments', 'demo-owner',
     dict(paymentDate=move_in.isoformat(), amount=750.25, paymentMethod='Cash'), 201)
demo_balance = call('GET', demo_invoice_path, 'demo-tenant')
assert demo_balance['amountPaid'] == 750.25 and demo_balance['balance'] == 2249.75
demo_collection_route = f'reports/rent-collection?year={move_in.year}&month={move_in.month}'
assert call('GET', demo_collection_route, 'demo-owner')['totals'] == dict(
    invoiced=3000, collected=750.25, outstanding=2249.75)

demo_repair = call('POST', 'maintenance-requests', 'demo-tenant', maintenance, 201)
assert demo_repair['leaseId'] == demo_lease['leaseId']
demo_repair_path = f"maintenance-requests/{demo_repair['requestId']}"
call('PATCH', demo_repair_path + '/status', 'demo-owner', dict(status='Resolved', ownerNotes='Tap replaced'))
assert call('GET', demo_repair_path, 'demo-tenant')['ownerNotes'] == 'Tap replaced'

assert call('POST', demo_lease_path + '/end', 'demo-owner',
            dict(actualEndDate=(move_in + timedelta(days=30)).isoformat()))['status'] == 'Ended'
assert call('GET', vacancy_path)['unitId'] == demo_unit_id
assert call('GET', demo_invoice_path, 'demo-tenant') == demo_balance
assert call('GET', occupancy_route, 'demo-owner')['items'][0]['occupancyRate'] == 0
print('New-account rental demo passed from registration through lease end and retained billing history.')

assert exercised == expected_operations, ('Routes without a successful request', sorted(expected_operations - exercised))
print(f'All {len(expected_operations)} documented API operations matched Swagger and returned a successful HTTP response.')
