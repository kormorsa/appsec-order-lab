import http from 'node:http';

// Mock of the FormCMS backend API, just enough for the storefront UI.
const svg = (bg, emoji) =>
  `<svg xmlns="http://www.w3.org/2000/svg" width="400" height="300"><rect width="400" height="300" fill="${bg}"/><text x="200" y="185" font-size="110" text-anchor="middle">${emoji}</text></svg>`;

const images = {
  '/files/salad.svg': svg('#dcfce7', '🥗'),
  '/files/poke.svg': svg('#dbeafe', '🍣'),
  '/files/toast.svg': svg('#fef3c7', '🥑'),
  '/files/smoothie.svg': svg('#fce7f3', '🫐'),
  '/files/quinoa.svg': svg('#ecfccb', '🥙'),
  '/files/parfait.svg': svg('#ede9fe', '🍓'),
};

const products = [
  { id: 1, name: 'Grilled Chicken Salad', salePrice: '180', pictures: { url: '/files/salad.svg' } },
  { id: 2, name: 'Salmon Poke Bowl', salePrice: '240', pictures: { url: '/files/poke.svg' } },
  { id: 3, name: 'Avocado Toast', salePrice: '150', pictures: { url: '/files/toast.svg' } },
  { id: 4, name: 'Berry Smoothie', salePrice: '120', pictures: { url: '/files/smoothie.svg' } },
  { id: 5, name: 'Quinoa Veggie Bowl', salePrice: '200', pictures: { url: '/files/quinoa.svg' } },
  { id: 6, name: 'Greek Yogurt Parfait', salePrice: '140', pictures: { url: '/files/parfait.svg' } },
];

http.createServer((req, res) => {
  const url = new URL(req.url, 'http://localhost');
  const json = (obj, code = 200) => {
    res.writeHead(code, { 'Content-Type': 'application/json' });
    res.end(JSON.stringify(obj));
  };

  if (url.pathname === '/api/queries/products') return json(products);
  if (url.pathname === '/api/login') return json({});
  if (url.pathname === '/api/entities/order/insert') return json({ id: 42 });
  if (url.pathname.startsWith('/api/entities/collection/order/'))
    return json({
      items: [
        { id: 1, count: 2, name: { name: 'Grilled Chicken Salad' } },
        { id: 2, count: 1, name: { name: 'Salmon Poke Bowl' } },
      ],
    });
  if (images[url.pathname]) {
    res.writeHead(200, { 'Content-Type': 'image/svg+xml' });
    return res.end(images[url.pathname]);
  }

  res.writeHead(404);
  res.end('not found');
}).listen(5265, () => console.log('mock backend on :5265'));
