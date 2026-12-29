import test from 'node:test';
import assert from 'node:assert/strict';
import { RopeParisonV1Client, ApiError } from './.test-build/client.js';

const problem = { type: 'about:blank', title: 'Forbidden', status: 403, code: 'forbidden', detail: 'Credential not accepted.', traceId: 'test', errors: null };

test('read methods send typed path/query and forward cancellation', async () => {
  const controller = new AbortController();
  const client = new RopeParisonV1Client('http://localhost:5169/', async (url, options) => {
    assert.equal(url, 'http://localhost:5169/api/v1/ropes/7?includeUnverified=false');
    assert.equal(options.method, 'GET');
    assert.equal(options.body, undefined);
    assert.equal(options.signal, controller.signal);
    return Response.json({ id: 7 });
  });
  assert.equal((await client.getRope(7, false, controller.signal)).id, 7);
});

test('moderator bodies stay out of URLs and problems are typed without retries', async () => {
  let calls = 0;
  const client = new RopeParisonV1Client('', async (url, options) => {
    calls++;
    assert.equal(url, '/api/v1/moderation/query');
    assert.equal(options.headers['Content-Type'], 'application/json');
    assert.equal(JSON.parse(options.body).credentials.password, 'synthetic');
    return Response.json(problem, { status: 403, headers: { 'Content-Type': 'application/problem+json' } });
  });
  await assert.rejects(client.queryModeration({ credentials: { password: 'synthetic' } }), error => error instanceof ApiError && error.problem.code === 'forbidden');
  assert.equal(calls, 1);
});

test('429 exposes retry guidance without automatically replaying the request', async () => {
  let calls = 0;
  const client = new RopeParisonV1Client('', async () => {
    calls++;
    return Response.json({ ...problem, status: 429, code: 'rate_limit_exceeded' }, { status: 429, headers: { 'Content-Type': 'application/problem+json', 'Retry-After': '45' } });
  });
  await assert.rejects(client.getBrands(), error => error instanceof ApiError && error.retryAfterSeconds === 45 && error.problem.code === 'rate_limit_exceeded');
  assert.equal(calls, 1);
});

test('204 is void; unexpected HTML failures disclose only status', async () => {
  const client = new RopeParisonV1Client('', async () => new Response(null, { status: 204 }));
  assert.equal(await client.rejectSubmission(1, { credentials: { password: 'synthetic' } }), undefined);
  const failing = new RopeParisonV1Client('', async () => new Response('private server details', { status: 500 }));
  await assert.rejects(failing.getBrands(), { message: 'HTTP 500' });
});

test('client preserves transport cancellation', async () => {
  const failure = new DOMException('Aborted', 'AbortError');
  const client = new RopeParisonV1Client('', async () => { throw failure; });
  await assert.rejects(client.getMetadata(), error => error === failure);
});

test('generated client reads the live local boundary', { skip: !process.env.ROPEPARISON_HTTP_URL }, async () => {
  const url = new URL(process.env.ROPEPARISON_HTTP_URL);
  assert.ok(['localhost', '127.0.0.1', '[::1]'].includes(url.hostname));
  const client = new RopeParisonV1Client(url.origin);
  assert.equal((await client.getMetadata()).version, 'v1');
  const page = await client.queryRopes({ take: 2 });
  assert.equal(page.items.length, 2);
  assert.ok(page.totalCount >= 2);
  assert.ok(page.items.every(rope => rope.verified));
  assert.equal((await client.getRope(page.items[0].id)).id, page.items[0].id);
  const publicOptions = await client.getRopeOptions();
  const allOptions = await client.getRopeOptions(true);
  assert.ok(allOptions.length >= publicOptions.length);
  const hidden = allOptions.find(rope => !publicOptions.some(published => published.id === rope.id));
  if (hidden) {
    await assert.rejects(client.getRope(hidden.id), error => error instanceof ApiError && error.problem.code === 'not_found');
    assert.equal((await client.getRope(hidden.id, true)).verified, false);
  }
  console.log(`Local API: ${publicOptions.length} published / ${allOptions.length} total ropes.`);
  await assert.rejects(client.getRope(0), error => error instanceof ApiError && error.problem.code === 'invalid_request');
});
