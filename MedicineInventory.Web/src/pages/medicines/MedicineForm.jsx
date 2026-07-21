import { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import * as medicinesApi from '../../api/medicinesApi';
import ValidationSummary from '../../components/ValidationSummary';

const emptyForm = {
  fullName: '',
  brand: '',
  notes: '',
  price: '',
  quantity: '',
  expiryDate: '',
};

function validate(form) {
  const errors = {};
  if (!form.fullName.trim()) errors.FullName = ['Full name is required.'];
  else if (form.fullName.length > 200) errors.FullName = ['Full name must be at most 200 characters.'];

  if (!form.brand.trim()) errors.Brand = ['Brand is required.'];
  else if (form.brand.length > 100) errors.Brand = ['Brand must be at most 100 characters.'];

  if (form.notes.length > 500) errors.Notes = ['Notes must be at most 500 characters.'];

  if (form.price === '' || Number(form.price) < 0.01) errors.Price = ['Price must be at least 0.01.'];

  if (form.quantity === '' || Number(form.quantity) < 0) errors.Quantity = ['Quantity must be 0 or greater.'];

  return errors;
}

export default function MedicineForm() {
  const { id } = useParams();
  const isEdit = Boolean(id);
  const navigate = useNavigate();

  const [form, setForm] = useState(emptyForm);
  const [errors, setErrors] = useState({});
  const [generalError, setGeneralError] = useState(null);
  const [loading, setLoading] = useState(isEdit);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    if (!isEdit) return;
    let cancelled = false;
    medicinesApi
      .getById(id)
      .then((medicine) => {
        if (cancelled) return;
        setForm({
          fullName: medicine.fullName ?? '',
          brand: medicine.brand ?? '',
          notes: medicine.notes ?? '',
          price: medicine.price ?? '',
          quantity: medicine.quantity ?? '',
          expiryDate: medicine.expiryDate ? medicine.expiryDate.slice(0, 10) : '',
        });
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
  }, [id, isEdit]);

  function handleChange(field) {
    return (e) => setForm((prev) => ({ ...prev, [field]: e.target.value }));
  }

  async function handleSubmit(e) {
    e.preventDefault();
    const validationErrors = validate(form);
    setErrors(validationErrors);
    if (Object.keys(validationErrors).length > 0) return;

    const dto = {
      id: isEdit ? Number(id) : 0,
      fullName: form.fullName.trim(),
      brand: form.brand.trim(),
      notes: form.notes.trim(),
      price: Number(form.price),
      quantity: Number(form.quantity),
      expiryDate: form.expiryDate,
    };

    setSaving(true);
    setGeneralError(null);
    try {
      if (isEdit) {
        await medicinesApi.update(id, dto);
        navigate('/medicines', { state: { success: 'Medicine updated successfully.' } });
      } else {
        await medicinesApi.create(dto);
        navigate('/medicines', { state: { success: 'Medicine added successfully.' } });
      }
    } catch (err) {
      setErrors(err.errors ?? {});
      setGeneralError(err.errors ? null : err.message);
      setSaving(false);
    }
  }

  if (loading) return <p className="text-muted">Loading...</p>;

  return (
    <>
      <h2>{isEdit ? 'Edit Medicine' : 'Add Medicine'}</h2>

      <form onSubmit={handleSubmit}>
        <ValidationSummary errors={generalError ? { General: [generalError] } : errors} />

        <div className="mb-3">
          <label htmlFor="fullName" className="form-label">Full Name</label>
          <input id="fullName" className="form-control" value={form.fullName} onChange={handleChange('fullName')} />
        </div>

        <div className="mb-3">
          <label htmlFor="brand" className="form-label">Brand</label>
          <input id="brand" className="form-control" value={form.brand} onChange={handleChange('brand')} />
        </div>

        <div className="mb-3">
          <label htmlFor="notes" className="form-label">Notes</label>
          <input id="notes" className="form-control" value={form.notes} onChange={handleChange('notes')} />
        </div>

        <div className="mb-3">
          <label htmlFor="price" className="form-label">Price</label>
          <input id="price" type="number" step="0.01" className="form-control" value={form.price} onChange={handleChange('price')} />
        </div>

        <div className="mb-3">
          <label htmlFor="quantity" className="form-label">Quantity</label>
          <input id="quantity" type="number" min="0" className="form-control" value={form.quantity} onChange={handleChange('quantity')} />
        </div>

        <div className="mb-3">
          <label htmlFor="expiryDate" className="form-label">Expiry Date</label>
          <input id="expiryDate" type="date" className="form-control" value={form.expiryDate} onChange={handleChange('expiryDate')} />
        </div>

        <button type="submit" className="btn btn-primary" disabled={saving}>
          Save
        </button>{' '}
        <button type="button" className="btn btn-secondary" onClick={() => navigate('/medicines')}>
          Cancel
        </button>
      </form>
    </>
  );
}
