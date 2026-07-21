import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Routes, Route } from 'react-router-dom';
import { describe, it, expect, vi, beforeEach } from 'vitest';
import MedicineDelete from './MedicineDelete';
import MedicinesList from './MedicinesList';
import * as medicinesApi from '../../api/medicinesApi';

vi.mock('../../api/medicinesApi');

beforeEach(() => {
  vi.resetAllMocks();
});

function renderApp(initialEntries) {
  return render(
    <MemoryRouter initialEntries={initialEntries}>
      <Routes>
        <Route path="/medicines" element={<MedicinesList />} />
        <Route path="/medicines/:id/delete" element={<MedicineDelete />} />
      </Routes>
    </MemoryRouter>
  );
}

const existingMedicine = {
  id: 1,
  fullName: 'Paracetamol',
  brand: 'Acme',
  notes: 'Fever',
  price: 10,
  quantity: 5,
  expiryDate: '2099-01-01T00:00:00',
};

describe('MedicineDelete', () => {
  it('shows the medicine details to confirm', async () => {
    medicinesApi.getById.mockResolvedValue(existingMedicine);

    renderApp(['/medicines/1/delete']);

    expect(await screen.findByText('Paracetamol')).toBeInTheDocument();
    expect(screen.getByText('Are you sure you want to delete this medicine?')).toBeInTheDocument();
  });

  it('deletes the medicine and navigates back with a success message', async () => {
    medicinesApi.getById.mockResolvedValue(existingMedicine);
    medicinesApi.remove.mockResolvedValue(null);
    medicinesApi.listOrSearch.mockResolvedValue([]);
    const user = userEvent.setup();

    renderApp(['/medicines/1/delete']);
    await screen.findByText('Paracetamol');

    await user.click(screen.getByRole('button', { name: 'Delete' }));

    await waitFor(() => expect(medicinesApi.remove).toHaveBeenCalledWith('1'));
    expect(await screen.findByText('Medicine deleted successfully.')).toBeInTheDocument();
  });

  it('shows an error and stays on the page when deletion fails', async () => {
    medicinesApi.getById.mockResolvedValue(existingMedicine);
    medicinesApi.remove.mockRejectedValue(new Error('Failed to delete medicine.'));
    const user = userEvent.setup();

    renderApp(['/medicines/1/delete']);
    await screen.findByText('Paracetamol');

    await user.click(screen.getByRole('button', { name: 'Delete' }));

    expect(await screen.findByText('Failed to delete medicine.')).toBeInTheDocument();
  });
});
