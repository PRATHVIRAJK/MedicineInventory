import { describe, it, expect, vi, beforeEach } from 'vitest';
import * as http from './http';
import * as medicinesApi from './medicinesApi';

vi.mock('./http');

beforeEach(() => {
  vi.resetAllMocks();
});

describe('medicinesApi', () => {
  it('listOrSearch() calls getAll() when the search term is empty', async () => {
    http.get.mockResolvedValue([]);

    await medicinesApi.listOrSearch('   ');

    expect(http.get).toHaveBeenCalledWith('/medicines');
  });

  it('listOrSearch() calls search() with the trimmed term when provided', async () => {
    http.get.mockResolvedValue([]);

    await medicinesApi.listOrSearch('  Amox  ');

    expect(http.get).toHaveBeenCalledWith('/medicines/search?name=Amox');
  });

  it('create() posts to /medicines', async () => {
    http.post.mockResolvedValue({ id: 1 });
    const dto = { fullName: 'Ibuprofen' };

    await medicinesApi.create(dto);

    expect(http.post).toHaveBeenCalledWith('/medicines', dto);
  });

  it('update() puts to /medicines/:id', async () => {
    http.put.mockResolvedValue(null);
    const dto = { fullName: 'Ibuprofen' };

    await medicinesApi.update(5, dto);

    expect(http.put).toHaveBeenCalledWith('/medicines/5', dto);
  });

  it('remove() deletes /medicines/:id', async () => {
    http.del.mockResolvedValue(null);

    await medicinesApi.remove(5);

    expect(http.del).toHaveBeenCalledWith('/medicines/5');
  });

  describe('isExpiringSoon', () => {
    it('is true when the expiry date is within 30 days', () => {
      const in10Days = new Date();
      in10Days.setDate(in10Days.getDate() + 10);

      expect(medicinesApi.isExpiringSoon({ expiryDate: in10Days.toISOString() })).toBe(true);
    });

    it('is false when the expiry date is more than 30 days away', () => {
      const in60Days = new Date();
      in60Days.setDate(in60Days.getDate() + 60);

      expect(medicinesApi.isExpiringSoon({ expiryDate: in60Days.toISOString() })).toBe(false);
    });
  });

  describe('isLowStock', () => {
    it('is true when quantity is below 10', () => {
      expect(medicinesApi.isLowStock({ quantity: 5 })).toBe(true);
    });

    it('is false when quantity is 10 or more', () => {
      expect(medicinesApi.isLowStock({ quantity: 10 })).toBe(false);
    });
  });
});
