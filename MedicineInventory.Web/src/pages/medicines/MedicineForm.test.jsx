import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Routes, Route } from 'react-router-dom';
import { describe, it, expect, vi, beforeEach } from 'vitest';
import MedicineForm from './MedicineForm';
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
        <Route path="/medicines/create" element={<MedicineForm />} />
        <Route path="/medicines/:id/edit" element={<MedicineForm />} />
      </Routes>
    </MemoryRouter>
  );
}

describe('MedicineForm - create', () => {
  it('shows validation errors and does not submit when required fields are empty', async () => {
    const user = userEvent.setup();
    renderApp(['/medicines/create']);

    await user.click(screen.getByRole('button', { name: 'Save' }));

    expect(await screen.findByText('Full name is required.')).toBeInTheDocument();
    expect(screen.getByText('Brand is required.')).toBeInTheDocument();
    expect(medicinesApi.create).not.toHaveBeenCalled();
  });

  it('submits the form and navigates to the list with a success message', async () => {
    medicinesApi.create.mockResolvedValue({ id: 1 });
    medicinesApi.listOrSearch.mockResolvedValue([]);
    const user = userEvent.setup();
    renderApp(['/medicines/create']);

    await user.type(screen.getByLabelText('Full Name'), 'Ibuprofen');
    await user.type(screen.getByLabelText('Brand'), 'Acme');
    await user.type(screen.getByLabelText('Price'), '9.99');
    await user.type(screen.getByLabelText('Quantity'), '15');
    await user.click(screen.getByRole('button', { name: 'Save' }));

    await waitFor(() =>
      expect(medicinesApi.create).toHaveBeenCalledWith(
        expect.objectContaining({ fullName: 'Ibuprofen', brand: 'Acme', price: 9.99, quantity: 15 })
      )
    );
    expect(await screen.findByText('Medicine added successfully.')).toBeInTheDocument();
  });

  it('shows server-side validation errors returned from the API', async () => {
    const error = new Error('One or more validation errors occurred.');
    error.errors = { FullName: ['Full name already exists.'] };
    medicinesApi.create.mockRejectedValue(error);
    const user = userEvent.setup();
    renderApp(['/medicines/create']);

    await user.type(screen.getByLabelText('Full Name'), 'Ibuprofen');
    await user.type(screen.getByLabelText('Brand'), 'Acme');
    await user.type(screen.getByLabelText('Price'), '9.99');
    await user.type(screen.getByLabelText('Quantity'), '15');
    await user.click(screen.getByRole('button', { name: 'Save' }));

    expect(await screen.findByText('Full name already exists.')).toBeInTheDocument();
  });
});

describe('MedicineForm - edit', () => {
  const existingMedicine = {
    id: 1,
    fullName: 'Paracetamol',
    brand: 'Acme',
    notes: 'Fever',
    price: 10,
    quantity: 5,
    expiryDate: '2099-01-01T00:00:00',
  };

  it('pre-fills the form from the existing medicine', async () => {
    medicinesApi.getById.mockResolvedValue(existingMedicine);

    renderApp(['/medicines/1/edit']);

    expect(await screen.findByDisplayValue('Paracetamol')).toBeInTheDocument();
    expect(screen.getByDisplayValue('Acme')).toBeInTheDocument();
  });

  it('submits an update and navigates back with a success message', async () => {
    medicinesApi.getById.mockResolvedValue(existingMedicine);
    medicinesApi.update.mockResolvedValue(null);
    medicinesApi.listOrSearch.mockResolvedValue([]);
    const user = userEvent.setup();

    renderApp(['/medicines/1/edit']);
    await screen.findByDisplayValue('Paracetamol');

    await user.click(screen.getByRole('button', { name: 'Save' }));

    await waitFor(() =>
      expect(medicinesApi.update).toHaveBeenCalledWith('1', expect.objectContaining({ fullName: 'Paracetamol' }))
    );
    expect(await screen.findByText('Medicine updated successfully.')).toBeInTheDocument();
  });
});
