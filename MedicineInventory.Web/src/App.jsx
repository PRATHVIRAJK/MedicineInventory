import { Navigate, Route, Routes } from 'react-router-dom';
import Layout from './components/Layout';
import MedicinesList from './pages/medicines/MedicinesList';
import MedicineForm from './pages/medicines/MedicineForm';
import MedicineDelete from './pages/medicines/MedicineDelete';
import SalesList from './pages/sales/SalesList';
import SaleForm from './pages/sales/SaleForm';

function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<Navigate to="/medicines" replace />} />
        <Route path="medicines" element={<MedicinesList />} />
        <Route path="medicines/create" element={<MedicineForm />} />
        <Route path="medicines/:id/edit" element={<MedicineForm />} />
        <Route path="medicines/:id/delete" element={<MedicineDelete />} />
        <Route path="sales" element={<SalesList />} />
        <Route path="sales/create" element={<SaleForm />} />
      </Route>
    </Routes>
  );
}

export default App
