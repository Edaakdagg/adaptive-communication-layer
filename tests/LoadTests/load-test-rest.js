import http from 'k6/http';
import { check, sleep } from 'k6';

// Testimizin Yük Profili (Aşamaları)
export const options = {
  stages: [
    { duration: '5s', target: 50 },  // 5 saniyede 50 sanal kullanıcıya (VU) tırman (Isınma)
    { duration: '20s', target: 50 }, // 20 saniye boyunca 50 kullanıcıyla aralıksız yüklen (Zirve Yük)
    { duration: '5s', target: 0 },   // 5 saniyede yükü sıfıra indir (Soğuma)
  ],
  thresholds: {
    // Akademik Başarı Kriterlerimiz:
    http_req_failed: ['rate<0.01'], // Hata oranı %1'in altında olmalı
    http_req_duration: ['p(95)<500'], // İsteklerin %95'i 500ms altında kalmalı
  },
};

export default function () {
  const url = 'http://localhost:5200/api/v1/order/create-rest';
  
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
    'Protokol REST mi?': (r) => r.body.includes('REST'),
  });

  // Kullanıcıların her istek arasında küçük bir nefes alması (10ms)
  sleep(0.01);
}