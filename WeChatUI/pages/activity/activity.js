// pages/activity/activity.js
const app = getApp();
Page({
  data: { activities: [], mapCenter: { latitude: 31.2304, longitude: 121.4737 }, selectedActivity: null },
  onLoad() {
    this.setData({
      activities: [
        { id: 1, name: '有机农场直采节', price: 123, originalPrice: 200, image: '/assets/images/activity_farm.jpg', rating: 4.8, reviews: 500, distance: '1.2km', lat: 31.23, lng: 121.48 },
        { id: 2, name: '精品海鲜市集', price: 234, originalPrice: 350, image: '/assets/images/activity_seafood.jpg', rating: 4.5, reviews: 320, distance: '2.1km', lat: 31.22, lng: 121.46 },
        { id: 3, name: '烘焙坊体验活动', price: 176, originalPrice: 250, image: '/assets/images/activity_bakery.jpg', rating: 4.7, reviews: 210, distance: '3.5km', lat: 31.24, lng: 121.49 }
      ]
    });
  },
  onActivityTap(e) { this.setData({ selectedActivity: e.currentTarget.dataset.id }); }
});
