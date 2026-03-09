import { useState } from 'react';
import './App.css';
import type { BinCollectionResult } from './types';
import BinCard from './BinCard';
import SearchForm from './SearchForm';

function App() {
  const [result, setResult] = useState<BinCollectionResult | null>(null);
  const [loading, setLoading] = useState(false);

  const handleSearch = async (postcode: string, houseNumber: string) => {
    setLoading(true);
    setResult(null);
    try {
      const params = new URLSearchParams({ postcode, houseNumber });
      const res = await fetch(`/api/bin?${params}`);
      const data: BinCollectionResult = await res.json();
      setResult(data);
    } catch {
      setResult({ success: false, error: 'Could not connect to the server.', collections: null });
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="app">
      <header className="app-header">
        <div className="header-icon">🗑️</div>
        <h1>Guildford Bin Day</h1>
        <p>Find your next bin collection dates</p>
      </header>

      <main className="app-main">
        <SearchForm onSearch={handleSearch} loading={loading} />

        {loading && (
          <div className="loading">
            <div className="spinner" />
            <p>Looking up your bin collection dates…<br />
              <small>This may take up to 30 seconds</small>
            </p>
          </div>
        )}

        {result && !result.success && (
          <div className="error-box">
            <span className="error-icon">⚠️</span>
            <p>{result.error}</p>
          </div>
        )}

        {result?.success && result.collections && (
          <section className="results">
            <h2>Your upcoming collections</h2>
            <div className="bin-grid">
              {result.collections.map((bin, i) => (
                <BinCard key={i} bin={bin} />
              ))}
            </div>
          </section>
        )}
      </main>

      <footer className="app-footer">
        <p>
          Data sourced from{' '}
          <a href="https://my.guildford.gov.uk/customers/s/view-bin-collections" target="_blank" rel="noreferrer">
            Guildford Borough Council
          </a>
        </p>
      </footer>
    </div>
  );
}

export default App;
