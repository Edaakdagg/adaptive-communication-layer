import http from 'k6/http';
import { check, sleep } from 'k6';

// Birebir AYNI Yük Profili (Adil bir yarış için)
export const options = {
  stages: [
    { duration: '5s', target: 50 },  // 5 saniyede 50 kullanıcı
    { duration: '20s', target: 50 }, // 20 saniye 50 kullanıcı ile bombardıman
    { duration: '5s', target: 0 },   // 5 saniyede soğuma
  ],
  thresholds: {
    http_req_failed: ['rate<0.01'],
    http_req_duration: ['p(95)<500'],
  },
};

export default function () {
  const url = 'http://localhost:5200/api/v1/order/create-grpc';
  
  const payload = JSON.stringify({
    productId: 101,
    quantity: 5,
  });

  const params = {
    headers: {
      'Content-Type': 'application/json',
    },
  };

  // İsteği gönder
  const res = http.post(url, payload, params);

  // Gelen yanıtın doğruluğunu kontrol et
  check(res, {
    'Durum Kodu 200 mü?': (r) => r.status === 200,
    'Protokol gRPC mi?': (r) => r.body.includes('gRPC'),
  });

  sleep(0.01);
}