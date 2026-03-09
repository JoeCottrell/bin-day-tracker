import { useState, type FormEvent } from 'react';

interface Props {
  onSearch: (postcode: string, houseNumber: string) => void;
  loading: boolean;
}

export default function SearchForm({ onSearch, loading }: Props) {
  const [postcode, setPostcode] = useState('');
  const [houseNumber, setHouseNumber] = useState('');

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    if (postcode.trim() && houseNumber.trim()) {
      onSearch(postcode.trim(), houseNumber.trim());
    }
  };

  return (
    <form className="search-form" onSubmit={handleSubmit}>
      <div className="form-group">
        <label htmlFor="postcode">Postcode</label>
        <input
          id="postcode"
          type="text"
          placeholder="e.g. GU1 3AB"
          value={postcode}
          onChange={e => setPostcode(e.target.value)}
          disabled={loading}
          required
        />
      </div>

      <div className="form-group">
        <label htmlFor="houseNumber">House number or name</label>
        <input
          id="houseNumber"
          type="text"
          placeholder="e.g. 12 or Rose Cottage"
          value={houseNumber}
          onChange={e => setHouseNumber(e.target.value)}
          disabled={loading}
          required
        />
      </div>

      <button type="submit" className="search-btn" disabled={loading || !postcode.trim() || !houseNumber.trim()}>
        {loading ? 'Searching…' : 'Find my bin day'}
      </button>
    </form>
  );
}
