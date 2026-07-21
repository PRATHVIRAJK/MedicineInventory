async function request(path, options = {}) {
  const response = await fetch(`/api${path}`, {
    headers: { 'Content-Type': 'application/json' },
    ...options,
  });

  if (!response.ok) {
    let message = `Request failed (${response.status})`;
    let errors = null;

    try {
      const body = await response.json();
      if (body?.errors) {
        errors = body.errors;
      }
      if (body?.title) {
        message = body.title;
      } else if (typeof body === 'string' && body) {
        message = body;
      }
    } catch {
      // response had no JSON body
    }

    const error = new Error(message);
    error.status = response.status;
    error.errors = errors;
    throw error;
  }

  if (response.status === 204) {
    return null;
  }

  const text = await response.text();
  return text ? JSON.parse(text) : null;
}

export function get(path) {
  return request(path);
}

export function post(path, body) {
  return request(path, { method: 'POST', body: JSON.stringify(body) });
}

export function put(path, body) {
  return request(path, { method: 'PUT', body: JSON.stringify(body) });
}

export function del(path) {
  return request(path, { method: 'DELETE' });
}
