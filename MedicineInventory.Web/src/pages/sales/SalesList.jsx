import { useEffect, useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import * as salesApi from '../../api/salesApi';
import Alert from '../../components/Alert';

export default function SalesList() {
  const [sales, setSales] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState(null);
  const location = useLocation();

  useEffect(() => {
    let cancelled = false;
    salesApi
      .getAll()
      .then((data) => {
        if (!cancelled) setSales(data ?? []);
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
  }, []);

  return (
    <>
      <div className="d-flex justify-content-between align-items-center mb-3">
        <h2>Sales</h2>
        <Link to="/sales/create" className="btn btn-primary">
          + Record Sale
        </Link>
      </div>

      <Alert type="success">{location.state?.success}</Alert>
      <Alert type="danger">{error}</Alert>

      {loading ? (
        <p className="text-muted">Loading...</p>
      ) : sales.length === 0 ? (
        <p className="text-muted">No sales found.</p>
      ) : (
        <table className="table table-striped table-bordered">
          <thead className="table-dark">
            <tr>
              <th>Medicine</th>
              <th>Quantity Sold</th>
              <th>Unit Price</th>
              <th>Total Amount</th>
              <th>Sale Date</th>
            </tr>
          </thead>
          <tbody>
            {sales.map((sale, index) => (
              <tr key={sale.id ?? index}>
                <td>{sale.medicineName}</td>
                <td>{sale.quantitySold}</td>
                <td>{sale.unitPrice.toLocaleString('en-IN', { style: 'currency', currency: 'INR' })}</td>
                <td>{sale.totalAmount.toLocaleString('en-IN', { style: 'currency', currency: 'INR' })}</td>
                <td>{new Date(sale.saleDate).toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' })}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </>
  );
}
