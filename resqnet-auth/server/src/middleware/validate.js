import { validationResult } from 'express-validator';
export function validate(req, res, next) {
  const result = validationResult(req);
  if (!result.isEmpty()) return res.status(400).json({ message: 'Please correct the highlighted fields.', errors: result.array() });
  next();
}
