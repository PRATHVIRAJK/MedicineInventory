import { get, post, put, del } from './http';

export function getAll() {
  return get('/medicines');
}

export function search(name) {
  return get(`/medicines/search?name=${encodeURIComponent(name)}`);
}

export function listOrSearch(searchTerm) {
  const term = searchTerm?.trim();
  return term ? search(term) : getAll();
}

export function getById(id) {
  return get(`/medicines/${id}`);
}

export function create(dto) {
  return post('/medicines', dto);
}

export function update(id, dto) {
  return put(`/medicines/${id}`, dto);
}

export function remove(id) {
  return del(`/medicines/${id}`);
}

export function isExpiringSoon(medicine) {
  const in30Days = new Date();
  in30Days.setDate(in30Days.getDate() + 30);
  return new Date(medicine.expiryDate) <= in30Days;
}

export function isLowStock(medicine) {
  return medicine.quantity < 10;
}
