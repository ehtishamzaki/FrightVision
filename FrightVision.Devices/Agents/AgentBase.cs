using FrightVision.Data.Model;
using FrightVision.Models;
using Microsoft.Extensions.Logging;

namespace FrightVision.Agents
{
    public abstract class AgentBase
    {
        #region Members

        private ILogger _logger;

        protected SceneEntity _scene;

        private DeviceStatus _status = DeviceStatus.Disconnected;

		public DeviceStatus Status
		{
			get { return _status; }
			protected set
			{ 
				if (value != _status)
				{
					_status = value;
					StatusChaged?.Invoke(value);
                }
            }
        }

        protected string LogPrefix { get; set; }

        public event Action<DeviceStatus>? StatusChaged;

        #endregion

        public AgentBase(SceneEntity scene, ILogger logger)
        {
            _logger = logger;
            _scene = scene;

            LogPrefix = $"[{_scene.Description}] ";
        }

        #region Control Method Stubs

        public abstract Task InitialiseAsync();

        public abstract Task StartAsync();

        public abstract Task StopAsync();

        protected async Task<T> ExecuteAsync<T>(Func<T> action)
        {
            LogDebug($"{action.Method.Name}");

            try
            {
                return await Task.Run(action);
            }
            catch (Exception ex)
            {
                if (ex is AggregateException aae && aae.InnerException != null)
                {
                    ex = aae.InnerException;
                }

                LogError($"{action.Method.Name} failed");

                Status = DeviceStatus.Error;

                throw ex;
            }
        }

        protected async Task ExecuteAsync(Action action)
        {
            LogDebug($"{action.Method.Name}");

            try
            {
                await Task.Run(action);
            }
            catch (Exception ex)
            {
                if (ex is AggregateException aae && aae.InnerException != null)
                {
                    ex = aae.InnerException;
                }

                LogError($"{action.Method.Name} failed");
                Status = DeviceStatus.Error;

                throw ex;
            }
        }

        #endregion

        #region Logging

        protected void LogDebug(string message)
        {
            _logger.LogDebug(LogPrefix + message);
        }

        protected void LogInfo(string message)
        {
            _logger.LogInformation(LogPrefix + message);
        }

        protected void LogWarning(string message)
        {
            _logger.LogWarning(LogPrefix + message);
        }

        protected void LogError(string message)
        {
            _logger.LogError(LogPrefix + message);
        }

        #endregion
    }
}
