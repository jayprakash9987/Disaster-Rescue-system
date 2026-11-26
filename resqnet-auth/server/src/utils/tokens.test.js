import assert from 'node:assert/strict';
import test from 'node:test';
import jwt from 'jsonwebtoken';
import { createRefreshToken, verifyRefreshToken } from './tokens.js';

process.env.JWT_REFRESH_SECRET = 'test-refresh-secret-that-is-at-least-32-characters';

test('refresh tokens are unique and identify their purpose', () => {
  const first = createRefreshToken({ id: 'user-123' }, false);
  const second = createRefreshToken({ id: 'user-123' }, false);
  const firstPayload = jwt.decode(first);

  assert.notEqual(first, second);
  assert.equal(firstPayload.type, 'refresh');
  assert.ok(firstPayload.jti);
  assert.equal(verifyRefreshToken(first).sub, 'user-123');
});

test('remember me extends refresh-token expiry to thirty days', () => {
  const regular = jwt.decode(createRefreshToken({ id: 'user-123' }, false));
  const remembered = jwt.decode(createRefreshToken({ id: 'user-123' }, true));

  assert.equal(regular.exp - regular.iat, 7 * 24 * 60 * 60);
  assert.equal(remembered.exp - remembered.iat, 30 * 24 * 60 * 60);
});

test('refresh verification rejects tokens with another purpose', () => {
  const wrongPurpose = jwt.sign(
    { sub: 'user-123', type: 'access' },
    process.env.JWT_REFRESH_SECRET,
    { expiresIn: '1m' }
  );

  assert.throws(() => verifyRefreshToken(wrongPurpose), /Invalid refresh token/);
});
