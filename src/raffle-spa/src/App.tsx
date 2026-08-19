import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import JoinPage from './pages/JoinPage'
import AdminPage from './pages/AdminPage'
import DrawPage from './pages/DrawPage'

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<Navigate to="/join" replace />} />
        <Route path="/join" element={<JoinPage />} />
        <Route path="/admin" element={<AdminPage />} />
        <Route path="/draw" element={<DrawPage />} />
      </Routes>
    </BrowserRouter>
  )
}
