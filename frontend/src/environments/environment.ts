// Production build. An empty apiUrl means "same site": on Netlify, /api/* is proxied to the hosted API,
// so the browser never needs to know the API's address (and no CORS setup is needed).
export const environment = {
  apiUrl: '',
};
