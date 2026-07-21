import { NavLink, Outlet } from 'react-router-dom';

function navLinkClass({ isActive }) {
  return `nav-link${isActive ? ' active fw-semibold' : ' text-dark'}`;
}

export default function Layout() {
  return (
    <>
      <header>
        <nav className="navbar navbar-expand-sm navbar-toggleable-sm navbar-light bg-white border-bottom box-shadow mb-3">
          <div className="container-fluid">
            <NavLink className="navbar-brand" to="/medicines">
              MedicineInventory
            </NavLink>
            <div className="navbar-collapse collapse d-sm-inline-flex justify-content-between">
              <ul className="navbar-nav flex-grow-1">
                <li className="nav-item">
                  <NavLink className={navLinkClass} to="/medicines">
                    Medicines
                  </NavLink>
                </li>
                <li className="nav-item">
                  <NavLink className={navLinkClass} to="/sales">
                    Sales
                  </NavLink>
                </li>
              </ul>
            </div>
          </div>
        </nav>
      </header>
      <div className="container">
        <main className="pb-3">
          <Outlet />
        </main>
      </div>
    </>
  );
}
