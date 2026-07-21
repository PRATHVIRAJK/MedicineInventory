import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Routes, Route } from 'react-router-dom';
import { describe, it, expect, vi, beforeEach } from 'vitest';
import MedicinesList from './MedicinesList';
import * as medicinesApi from '../../api/medicinesApi';

vi.mock('../../api/medicinesApi', async () => {
  const actual = await vi.importActual('../../api/medicinesApi');
  return { ...actual, listOrSearch: vi.fn() };
});

beforeEach(() => {
  vi.resetAllMocks();
});

function renderList(initialEntries = ['/medicines']) {
  return render(
    <MemoryRouter initialEntries={initialEntries}>
      <Routes>
        <Route path="/medicines" element={<MedicinesList />} />
      </Routes>
    </MemoryRouter>
  );
}

describe('MedicinesList', () => {
  it('shows loading then renders the medicines table', async () => {
    medicinesApi.listOrSearch.mockResolvedValue([
      { id: 1, fullName: 'Paracetamol', notes: 'Fever', price: 10, quantity: 5, expiryDate: '2099-01-01' },
    ]);

    renderList();

    expect(screen.getByText('Loading...')).toBeInTheDocument();
    await waitFor(() => expect(screen.getByText('Paracetamol')).toBeInTheDocument());
  });

  it('shows "No medicines found." when the list is empty', async () => {
    medicinesApi.listOrSearch.mockResolvedValue([]);

    renderList();

    await waitFor(() => expect(screen.getByText('No medicines found.')).toBeInTheDocument());
  });

  it('shows the request error when the fetch fails', async () => {
    medicinesApi.listOrSearch.mockRejectedValue(new Error('Network error'));

    renderList();

    await waitFor(() => expect(screen.getByText('Network error')).toBeInTheDocument());
  });

  it('shows the success banner passed via navigation state', async () => {
    medicinesApi.listOrSearch.mockResolvedValue([]);

    render(
      <MemoryRouter initialEntries={[{ pathname: '/medicines', state: { success: 'Medicine added successfully.' } }]}>
        <Routes>
          <Route path="/medicines" element={<MedicinesList />} />
        </Routes>
      </MemoryRouter>
    );

    await waitFor(() => expect(screen.getByText('Medicine added successfully.')).toBeInTheDocument());
  });

  it('flags expiring-soon and low-stock rows', async () => {
    medicinesApi.listOrSearch.mockResolvedValue([
      { id: 1, fullName: 'Expiring Soon', notes: '', price: 1, quantity: 50, expiryDate: new Date().toISOString() },
      { id: 2, fullName: 'Low Stock', notes: '', price: 1, quantity: 2, expiryDate: '2099-01-01' },
    ]);

    renderList();

    const expiringRow = await screen.findByText('Expiring Soon');
    const lowStockRow = await screen.findByText('Low Stock');

    expect(expiringRow.closest('tr')).toHaveClass('table-danger');
    expect(lowStockRow.closest('tr')).toHaveClass('table-warning');
  });

  it('searches by name when the search form is submitted', async () => {
    medicinesApi.listOrSearch.mockResolvedValue([]);
    const user = userEvent.setup();

    renderList();
    await waitFor(() => expect(medicinesApi.listOrSearch).toHaveBeenCalledWith(''));

    await user.type(screen.getByPlaceholderText('Search by medicine name...'), 'Amox');
    await user.click(screen.getByRole('button', { name: 'Search' }));

    await waitFor(() => expect(medicinesApi.listOrSearch).toHaveBeenCalledWith('Amox'));
  });
});
