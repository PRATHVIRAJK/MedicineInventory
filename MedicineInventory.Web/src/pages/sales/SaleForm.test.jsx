import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Routes, Route } from 'react-router-dom';
import { describe, it, expect, vi, beforeEach } from 'vitest';
import SaleForm from './SaleForm';
import SalesList from './SalesList';
import * as medicinesApi from '../../api/medicinesApi';
import * as salesApi from '../../api/salesApi';

vi.mock('../../api/medicinesApi');
vi.mock('../../api/salesApi');

function renderSaleForm() {
  return render(
    <MemoryRouter initialEntries={['/sales/create']}>
      <Routes>
        <Route path="/sales" element={<SalesList />} />
        <Route path="/sales/create" element={<SaleForm />} />
      </Routes>
    </MemoryRouter>
  );
}

beforeEach(() => {
  vi.resetAllMocks();
  medicinesApi.getAll.mockResolvedValue([{ id: 1, fullName: 'Paracetamol' }]);
});

describe('SaleForm', () => {
  it('loads the medicines into the dropdown', async () => {
    renderSaleForm();

    expect(await screen.findByRole('option', { name: 'Paracetamol' })).toBeInTheDocument();
  });

  it('wont submit without a medicine, quantity and price', async () => {
    const user = userEvent.setup();
    renderSaleForm();
    await screen.findByRole('option', { name: 'Paracetamol' });

    await user.click(screen.getByRole('button', { name: 'Record Sale' }));

    expect(await screen.findByText('Please select a medicine.')).toBeInTheDocument();
    expect(salesApi.create).not.toHaveBeenCalled();
  });

  it('records the sale and sends the user back to the sales list', async () => {
    salesApi.create.mockResolvedValue(null);
    salesApi.getAll.mockResolvedValue([]);
    const user = userEvent.setup();

    renderSaleForm();
    await screen.findByRole('option', { name: 'Paracetamol' });

    await user.selectOptions(screen.getByLabelText('Medicine'), '1');
    await user.type(screen.getByLabelText('Quantity Sold'), '3');
    await user.type(screen.getByLabelText('Unit Price'), '5.5');
    await user.click(screen.getByRole('button', { name: 'Record Sale' }));

    await waitFor(() => expect(salesApi.create).toHaveBeenCalledTimes(1));

    const [dto] = salesApi.create.mock.calls[0];
    expect(dto.medicineId).toBe(1);
    expect(dto.medicineName).toBe('Paracetamol');
    expect(dto.quantitySold).toBe(3);
    expect(dto.unitPrice).toBe(5.5);
    expect(dto.totalAmount).toBe(16.5);

    expect(await screen.findByText('Sale recorded successfully.')).toBeInTheDocument();
  });
});
