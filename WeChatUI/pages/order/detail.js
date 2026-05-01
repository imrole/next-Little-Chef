// pages/order/detail.js
const app = getApp();
Page({
  data: { order: null },
  async onLoad({ id }) {
    const order = await app.get(`/orders/${id}`).catch(() => null);
    this.setData({ order });
  }
});
