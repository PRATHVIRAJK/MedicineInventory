import { render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter, Routes, Route } from 'react-router-dom';
import { describe, it, expect, vi, beforeEach } from 'vitest';
import SalesList from './SalesList';
import * as salesApi from '../../api/salesApi';

vi.mock('../../api/salesApi');

beforeEach(() => {
  vi.resetAllMocks();
});

function renderList(initialEntries = ['/sales']) {
  return render(
    <MemoryRouter initialEntries={initialEntries}>
      <Routes>
        <Route path="/sales" element={<SalesList />} />
      </Routes>
    </MemoryRouter>
  );
}

describe('SalesList', () => {
  it('renders the sales table once data loads', async () => {
    salesApi.getAll.mockResolvedValue([
      { id: 1, medicineName: 'Paracetamol', quantitySold: 2, unitPrice: 5, totalAmount: 10, saleDate: '2026-01-01' },
    ]);

    renderList();

    expect(screen.getByText('Loading...')).toBeInTheDocument();
    await waitFor(() => expect(screen.getByText('Paracetamol')).toBeInTheDocument());
  });

  it('shows "No sales found." when the list is empty', async () => {
    salesApi.getAll.mockResolvedValue([]);

    renderList();

    await waitFor(() => expect(screen.getByText('No sales found.')).toBeInTheDocument());
  });

  it('shows the success banner passed via navigation state', async () => {
    salesApi.getAll.mockResolvedValue([]);

    render(
      <MemoryRouter initialEntries={[{ pathname: '/sales', state: { success: 'Sale recorded successfully.' } }]}>
        <Routes>
          <Route path="/sales" element={<SalesList />} />
        </Routes>
      </MemoryRouter>
    );

    await waitFor(() => expect(screen.getByText('Sale recorded successfully.')).toBeInTheDocument());
  });
});
