import { useEffect, useState } from 'react';
import { Link, useLocation, useSearchParams } from 'react-router-dom';
import * as medicinesApi from '../../api/medicinesApi';
import Alert from '../../components/Alert';

export default function MedicinesList() {
  const [searchParams, setSearchParams] = useSearchParams();
  const searchTerm = searchParams.get('searchTerm') ?? '';
  const [searchInput, setSearchInput] = useState(searchTerm);
  const [medicines, setMedicines] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const location = useLocation();

  useEffect(() => {
    setSearchInput(searchTerm);
  }, [searchTerm]);

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    medicinesApi
      .listOrSearch(searchTerm)
      .then((data) => {
        if (!cancelled) setMedicines(data ?? []);
      })
      .catch((err) => {
        if (!cancelled) setError(err.message);
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, [searchTerm]);

  function handleSearchSubmit(e) {
    e.preventDefault();
    const trimmed = searchInput.trim();
    setSearchParams(trimmed ? { searchTerm: trimmed } : {});
  }

  return (
    <>
      <div className="d-flex justify-content-between align-items-center mb-3">
        <h2>Medicine Inventory</h2>
        <Link to="/medicines/create" className="btn btn-primary">
          + Add Medicine
        </Link>
      </div>

      <form onSubmit={handleSearchSubmit} className="mb-3 d-flex gap-2">
        <input
          type="text"
          value={searchInput}
          onChange={(e) => setSearchInput(e.target.value)}
          className="form-control"
          placeholder="Search by medicine name..."
        />
        <button type="submit" className="btn btn-outline-primary">
          Search
        </button>
        {searchTerm && (
          <Link to="/medicines" className="btn btn-outline-secondary">
            Clear
          </Link>
        )}
      </form>

      <Alert type="success">{location.state?.success}</Alert>
      <Alert type="danger">{error}</Alert>

      {loading ? (
        <p className="text-muted">Loading...</p>
      ) : medicines.length === 0 ? (
        <p className="text-muted">No medicines found.</p>
      ) : (
        <>
          <div className="mb-2">
            <span className="badge" style={{ backgroundColor: '#f8d7da', color: '#842029' }}>
              Expiring within 30 days
            </span>{' '}
            <span className="badge" style={{ backgroundColor: '#fff3cd', color: '#664d03' }}>
              Low stock (below 10)
            </span>
          </div>

          <table className="table table-striped table-bordered">
            <thead className="table-dark">
              <tr>
                <th>Name</th>
                <th>Category</th>
                <th>Price</th>
                <th>Stock Quantity</th>
                <th>Expiry Date</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              {medicines.map((medicine) => {
                const expiringSoon = medicinesApi.isExpiringSoon(medicine);
                const lowStock = medicinesApi.isLowStock(medicine);
                const rowClass = expiringSoon ? 'table-danger' : lowStock ? 'table-warning' : '';
                return (
                  <tr key={medicine.id} className={rowClass}>
                    <td>{medicine.fullName}</td>
                    <td>{medicine.notes}</td>
                    <td>{medicine.price.toLocaleString('en-IN', { style: 'currency', currency: 'INR' })}</td>
                    <td>{medicine.quantity}</td>
                    <td>{new Date(medicine.expiryDate).toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' })}</td>
                    <td>
                      <Link to={`/medicines/${medicine.id}/edit`} className="btn btn-sm btn-outline-secondary">
                        Edit
                      </Link>{' '}
                      <Link to={`/medicines/${medicine.id}/delete`} className="btn btn-sm btn-outline-danger">
                        Delete
                      </Link>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </>
      )}
    </>
  );
}
