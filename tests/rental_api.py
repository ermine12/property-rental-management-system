"""Run against a disposable, development-seeded local SQL Server database."""
import json
from concurrent.futures import ThreadPoolExecutor
from datetime import date, timedelta
from urllib.error import HTTPError
from urllib.request import Request, urlopen
from uuid import uuid4

base = 'http://127.0.0.1:5188'
tag = uuid4().hex[:10]
tokens = {}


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
    if expected is None:
        return response.status
    assert response.status == expected, (method, path, response.status, data[:500])
    if expected == 201:
        assert response.headers['Location']
    return json.loads(data) if data else None


def login(actor, email, password):
    tokens[actor] = call('POST', 'auth/login', body=dict(email=email, password=password))['accessToken']


with urlopen(base + '/swagger/v1/swagger.json') as swagger:
    paths = json.load(swagger)['paths']
    assert sum(len(v) for v in paths.values()) >= 31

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
