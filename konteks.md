Admin (Operator Kereta)
Fitur Auth: Login & Logout via CLI (Factory Method).
Fitur Manajemen Akun ✅
Menambah Akun Petugas (Username Petugas, Nama Petugas, Password, Kode Stasiun). ✅
Melihat Daftar Jadwal Kereta (tabel teks). ✅
Menghapus Jadwal Kereta. ✅
Fitur Manajemen Jadwal Kereta (CRUD Dasar):✅
Menambah Jadwal Kereta (Nama Kereta, Rute Asal–Tujuan, Tanggal/Jam, Harga, Jumlah Kursi). ✅
Melihat Daftar Jadwal Kereta (tabel teks).✅
Menghapus Jadwal Kereta.✅

Customer (Penumpang)
Fitur Auth: Login & Register sederhana (Username, Password, Nama/NIK) via CLI (Factory Method). ✅
Fitur Pencarian & Pemesanan Tiket: 
Melihat & mencari jadwal kereta berdasarkan Stasiun Asal dan Tujuan.
Memesan tiket & memilih nomor kursi yang masih tersedia (Singleton Storage).
Fitur Pembayaran (Checkout):
Memilih metode pembayaran (misal: Virtual Account atau E-Wallet) dan melakukan konfirmasi bayar di terminal (Strategy Pattern).
Fitur E-Ticket & Kode Redeem:
Melihat daftar tiket milik sendiri beserta statusnya (UNPAID / PAID / REDEEMED) (State Pattern). ✅

Petugas Stasiun (Gate Officer)
Fitur Auth: Login & Logout via CLI (Factory Method). ✅
Fitur Validasi Boarding (Redeem Tiket): ✅
Menginput Kode Redeem penumpang di terminal. ✅
Sistem memvalidasi status tiket: jika PAID, status langsung berubah menjadi REDEEMED (hangus) dan penumpang diizinkan masuk; jika UNPAID atau sudah REDEEMED, akses ditolak (State Pattern). ✅

Menerapkan MVC tapi berbasis CLI

