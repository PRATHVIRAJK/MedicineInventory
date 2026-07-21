import { describe, it, expect, vi, beforeEach } from 'vitest';
import { get, post, put, del } from './http';

function jsonResponse(body, status = 200) {
  return {
    ok: status >= 200 && status < 300,
    status,
    json: () => Promise.resolve(body),
    text: () => Promise.resolve(JSON.stringify(body)),
  };
}

beforeEach(() => {
  global.fetch = vi.fn();
});

describe('http client', () => {
  it('get() calls fetch with the /api prefix and returns parsed JSON', async () => {
    global.fetch.mockResolvedValue(jsonResponse({ id: 1 }));

    const result = await get('/medicines/1');

    expect(global.fetch).toHaveBeenCalledWith('/api/medicines/1', expect.objectContaining({ headers: expect.any(Object) }));
    expect(result).toEqual({ id: 1 });
  });

  it('post() sends a JSON body with POST method', async () => {
    global.fetch.mockResolvedValue(jsonResponse({ id: 2 }, 201));

    await post('/medicines', { fullName: 'Aspirin' });

    expect(global.fetch).toHaveBeenCalledWith(
      '/api/medicines',
      expect.objectContaining({ method: 'POST', body: JSON.stringify({ fullName: 'Aspirin' }) })
    );
  });

  it('put() sends a JSON body with PUT method', async () => {
    global.fetch.mockResolvedValue(jsonResponse(null, 204));

    await put('/medicines/1', { fullName: 'Updated' });

    expect(global.fetch).toHaveBeenCalledWith(
      '/api/medicines/1',
      expect.objectContaining({ method: 'PUT', body: JSON.stringify({ fullName: 'Updated' }) })
    );
  });

  it('del() sends a DELETE request', async () => {
    global.fetch.mockResolvedValue(jsonResponse(null, 204));

    await del('/medicines/1');

    expect(global.fetch).toHaveBeenCalledWith('/api/medicines/1', expect.objectContaining({ method: 'DELETE' }));
  });

  it('returns null for a 204 No Content response', async () => {
    global.fetch.mockResolvedValue(jsonResponse(null, 204));

    const result = await del('/medicines/1');

    expect(result).toBeNull();
  });

  it('throws with the validation errors when the response is a 400 ValidationProblemDetails', async () => {
    global.fetch.mockResolvedValue(
      jsonResponse({ title: 'One or more validation errors occurred.', errors: { FullName: ['Full name is required.'] } }, 400)
    );

    await expect(post('/medicines', {})).rejects.toMatchObject({
      message: 'One or more validation errors occurred.',
      errors: { FullName: ['Full name is required.'] },
    });
  });

  it('throws a generic error when the response has no JSON body', async () => {
    global.fetch.mockResolvedValue({
      ok: false,
      status: 500,
      json: () => Promise.reject(new Error('not json')),
    });

    await expect(get('/medicines')).rejects.toMatchObject({ message: 'Request failed (500)', status: 500 });
  });
});
