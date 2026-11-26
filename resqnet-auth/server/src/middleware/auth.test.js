import assert from 'node:assert/strict';
import test from 'node:test';
import { requireRole } from './auth.js';

function response() {
  return {
    statusCode: null,
    body: null,
    status(code) {
      this.statusCode = code;
      return this;
    },
    json(body) {
      this.body = body;
      return this;
    }
  };
}

test('role authorization denies a signed-in user with another role', () => {
  const res = response();
  let continued = false;

  requireRole('admin')({ user: { role: 'candidate' } }, res, () => { continued = true; });

  assert.equal(res.statusCode, 403);
  assert.equal(continued, false);
});

test('role authorization permits an allowed user', () => {
  const res = response();
  let continued = false;

  requireRole('candidate', 'recruiter')({ user: { role: 'recruiter' } }, res, () => { continued = true; });

  assert.equal(continued, true);
  assert.equal(res.statusCode, null);
});
