import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter } from 'react-router-dom';
import 'bootstrap/dist/css/bootstrap.min.css';
import '@fontsource-variable/fraunces';
import '@fontsource-variable/inter';
import './stiller.css';
import App from './App';
import { OturumSaglayici } from './baglam/OturumBaglami';

createRoot(document.getElementById('root')).render(
  <StrictMode>
    <BrowserRouter>
      <OturumSaglayici>
        <App />
      </OturumSaglayici>
    </BrowserRouter>
  </StrictMode>
);
