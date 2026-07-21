import { useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import * as medicinesApi from '../../api/medicinesApi';
import * as salesApi from '../../api/salesApi';
import ValidationSummary from '../../components/ValidationSummary';

function validate(form) {
  const errors = {};
  if (!form.medicineId) errors.MedicineId = ['Please select a medicine.'];
  if (form.quantitySold === '' || Number(form.quantitySold) < 1) errors.QuantitySold = ['Quantity sold must be at least 1.'];
  if (form.unitPrice === '' || Number(form.unitPrice) < 0.01) errors.UnitPrice = ['Unit price must be at least 0.01.'];
  return errors;
}

export default function SaleForm() {
  const navigate = useNavigate();
  const [medicines, setMedicines] = useState([]);
  const [form, setForm] = useState({ medicineId: '', quantitySold: '', unitPrice: '' });
  const [errors, setErrors] = useState({});
  const [generalError, setGeneralError] = useState(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    let cancelled = false;
    medicinesApi
      .getAll()
      .then((data) => {
        if (!cancelled) setMedicines(data ?? []);
      })
      .catch((err) => {
        if (!cancelled) setGeneralError(err.message);
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, []);

  function handleChange(field) {
    return (e) => setForm((prev) => ({ ...prev, [field]: e.target.value }));
  }

  async function handleSubmit(e) {
    e.preventDefault();
    const validationErrors = validate(form);
    setErrors(validationErrors);
    if (Object.keys(validationErrors).length > 0) return;

    const medicine = medicines.find((m) => String(m.id) === String(form.medicineId));
    const quantitySold = Number(form.quantitySold);
    const unitPrice = Number(form.unitPrice);

    const dto = {
      medicineId: Number(form.medicineId),
      medicineName: medicine?.fullName ?? '',
      quantitySold,
      unitPrice,
      totalAmount: quantitySold * unitPrice,
      saleDate: new Date().toISOString(),
    };

    setSaving(true);
    setGeneralError(null);
    try {
      await salesApi.create(dto);
      navigate('/sales', { state: { success: 'Sale recorded successfully.' } });
    } catch (err) {
      setErrors(err.errors ?? {});
      setGeneralError(err.errors ? null : err.message);
      setSaving(false);
    }
  }

  if (loading) return <p className="text-muted">Loading...</p>;

  return (
    <>
      <h2>Record Sale</h2>

      <form onSubmit={handleSubmit}>
        <ValidationSummary errors={generalError ? { General: [generalError] } : errors} />

        <div className="mb-3">
          <label htmlFor="medicineId" className="form-label">Medicine</label>
          <select id="medicineId" className="form-select" value={form.medicineId} onChange={handleChange('medicineId')}>
            <option value="">-- Select Medicine --</option>
            {medicines.map((medicine) => (
              <option key={medicine.id} value={medicine.id}>
                {medicine.fullName}
              </option>
            ))}
          </select>
        </div>

        <div className="mb-3">
          <label htmlFor="quantitySold" className="form-label">Quantity Sold</label>
          <input id="quantitySold" type="number" min="1" className="form-control" value={form.quantitySold} onChange={handleChange('quantitySold')} />
        </div>

        <div className="mb-3">
          <label htmlFor="unitPrice" className="form-label">Unit Price</label>
          <input id="unitPrice" type="number" step="0.01" className="form-control" value={form.unitPrice} onChange={handleChange('unitPrice')} />
        </div>

        <button type="submit" className="btn btn-primary" disabled={saving}>
          Record Sale
        </button>{' '}
        <button type="button" className="btn btn-secondary" onClick={() => navigate('/sales')}>
          Cancel
        </button>
      </form>
    </>
  );
}
