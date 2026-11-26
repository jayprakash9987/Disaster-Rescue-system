export function notFound(req, res) { res.status(404).json({ message: 'Route not found.' }); }
export function errorHandler(error, req, res, next) {
  if (res.headersSent) return next(error);
  console.error(error);
  if (error.code === 11000) return res.status(409).json({ message: 'An account with that email or Google account already exists.' });
  const status = error.statusCode || (error.name === 'ValidationError' ? 400 : 500);
  res.status(status).json({ message: status === 500 ? 'An unexpected server error occurred.' : error.message });
}
