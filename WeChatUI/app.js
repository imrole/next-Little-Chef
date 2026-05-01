// app.js - 全局逻辑
const BASE_URL = 'http://localhost:5000/api';

App({
  globalData: {
    userInfo: null,
    token: null,
    cartCount: 0,
    BASE_URL
  },

  onLaunch() {
    const token = wx.getStorageSync('token');
    const userInfo = wx.getStorageSync('userInfo');
    if (token) {
      this.globalData.token = token;
      this.globalData.userInfo = userInfo;
    }
    this.updateCartCount();
  },

  // 通用请求方法
  request(method, url, data = {}) {
    return new Promise((resolve, reject) => {
      wx.request({
        url: `${BASE_URL}${url}`,
        method,
        data,
        header: {
          'Content-Type': 'application/json',
          ...(this.globalData.token ? { Authorization: `Bearer ${this.globalData.token}` } : {})
        },
        success: res => {
          if (res.statusCode >= 200 && res.statusCode < 300) {
            resolve(res.data);
          } else if (res.statusCode === 401) {
            wx.navigateTo({ url: '/pages/login/login' });
            reject(res);
          } else {
            reject(res);
          }
        },
        fail: reject
      });
    });
  },

  get(url, data) { return this.request('GET', url, data); },
  post(url, data) { return this.request('POST', url, data); },
  put(url, data) { return this.request('PUT', url, data); },

  // 购物车
  getCart() {
    return wx.getStorageSync('cart') || [];
  },
  saveCart(cart) {
    wx.setStorageSync('cart', cart);
    this.globalData.cartCount = cart.reduce((s, i) => s + i.quantity, 0);
  },
  addToCart(product, quantity = 1) {
    const cart = this.getCart();
    const idx = cart.findIndex(i => i.id === product.id);
    if (idx >= 0) {
      cart[idx].quantity += quantity;
    } else {
      cart.push({ ...product, quantity });
    }
    this.saveCart(cart);
    return cart;
  },
  updateCartCount() {
    const cart = this.getCart();
    this.globalData.cartCount = cart.reduce((s, i) => s + i.quantity, 0);
  }
});
