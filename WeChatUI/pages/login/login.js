// pages/login/login.js
const app = getApp();
Page({
  data: { loading: false },
  async onWxLogin() {
    this.setData({ loading: true });
    const loginRes = await new Promise((res, rej) => wx.login({ success: res, fail: rej }));
    const result = await app.post('/auth/wx-login', { code: loginRes.code }).catch(() => null);
    this.setData({ loading: false });
    if (result?.token) {
      wx.setStorageSync('token', result.token);
      app.globalData.token = result.token;
      wx.showToast({ title: '登录成功', icon: 'success' });
      wx.navigateBack({ delta: 1 });
    } else {
      wx.showToast({ title: '登录失败，请重试', icon: 'none' });
    }
  }
});
