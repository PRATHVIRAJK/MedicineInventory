import { get, post } from './http';

export function getAll() {
  return get('/sales');
}

export function create(dto) {
  return post('/sales', dto);
}
