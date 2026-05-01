// pages/profile/profile.js
const app = getApp();
Page({
  data: { userInfo: null, isLoggedIn: false },
  onShow() {
    this.setData({ userInfo: app.globalData.userInfo, isLoggedIn: !!app.globalData.token });
  },
  onLogin() { wx.navigateTo({ url: '/pages/login/login' }); },
  onOrders() { wx.navigateTo({ url: '/pages/order/order' }); },
  onLogout() {
    app.globalData.token = null; app.globalData.userInfo = null;
    wx.removeStorageSync('token'); wx.removeStorageSync('userInfo');
    this.setData({ isLoggedIn: false });
    wx.showToast({ title: '已退出', icon: 'success' });
  }
});
