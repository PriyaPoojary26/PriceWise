// Production build. The browser calls the API on Render directly (CORS allows the Netlify site).
// Not proxied through Netlify: its proxy gives up after about 26 seconds, and a sleeping free Render
// server can take longer than that to wake up and answer the first search.
export const environment = {
  apiUrl: 'https://pricewise-api-nqud.onrender.com',
};
