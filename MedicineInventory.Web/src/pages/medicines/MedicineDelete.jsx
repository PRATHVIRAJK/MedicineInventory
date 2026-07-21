import { useEffect, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import * as medicinesApi from '../../api/medicinesApi';
import Alert from '../../components/Alert';

export default function MedicineDelete() {
  const { id } = useParams();
  const navigate = useNavigate();
  const [medicine, setMedicine] = useState(null);
  const [error, setError] = useState(null);
  const [deleting, setDeleting] = useState(false);

  useEffect(() => {
    let cancelled = false;
    medicinesApi
      .getById(id)
      .then((data) => {
        if (!cancelled) setMedicine(data);
      })
      .catch((err) => {
        if (!cancelled) setError(err.message);
      });
    return () => {
      cancelled = true;
    };
  }, [id]);

  async function handleDelete(e) {
    e.preventDefault();
    setDeleting(true);
    try {
      await medicinesApi.remove(id);
      navigate('/medicines', { state: { success: 'Medicine deleted successfully.' } });
    } catch (err) {
      setError(err.message);
      setDeleting(false);
    }
  }

  if (error && !medicine) return <Alert type="danger">{error}</Alert>;
  if (!medicine) return <p className="text-muted">Loading...</p>;

  return (
    <>
      <h2>Delete Medicine</h2>
      <p>Are you sure you want to delete this medicine?</p>

      <Alert type="danger">{error}</Alert>

      <dl className="row">
        <dt className="col-sm-2">Name</dt>
        <dd className="col-sm-10">{medicine.fullName}</dd>

        <dt className="col-sm-2">Brand</dt>
        <dd className="col-sm-10">{medicine.brand}</dd>

        <dt className="col-sm-2">Notes</dt>
        <dd className="col-sm-10">{medicine.notes}</dd>

        <dt className="col-sm-2">Price</dt>
        <dd className="col-sm-10">{medicine.price.toLocaleString('en-IN', { style: 'currency', currency: 'INR' })}</dd>

        <dt className="col-sm-2">Quantity</dt>
        <dd className="col-sm-10">{medicine.quantity}</dd>

        <dt className="col-sm-2">Expiry Date</dt>
        <dd className="col-sm-10">
          {new Date(medicine.expiryDate).toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' })}
        </dd>
      </dl>

      <form onSubmit={handleDelete}>
        <button type="submit" className="btn btn-danger" disabled={deleting}>
          Delete
        </button>{' '}
        <button type="button" className="btn btn-secondary" onClick={() => navigate('/medicines')}>
          Cancel
        </button>
      </form>
    </>
  );
}
