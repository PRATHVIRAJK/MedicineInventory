import { describe, it, expect, vi, beforeEach } from 'vitest';
import * as http from './http';
import * as salesApi from './salesApi';

vi.mock('./http');

beforeEach(() => {
  vi.resetAllMocks();
});

describe('salesApi', () => {
  it('getAll() fetches /sales', async () => {
    http.get.mockResolvedValue([]);

    await salesApi.getAll();

    expect(http.get).toHaveBeenCalledWith('/sales');
  });

  it('create() posts to /sales', async () => {
    http.post.mockResolvedValue(null);
    const dto = { medicineId: 1, quantitySold: 2, unitPrice: 5 };

    await salesApi.create(dto);

    expect(http.post).toHaveBeenCalledWith('/sales', dto);
  });
});
